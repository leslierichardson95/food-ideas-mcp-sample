using System.Text.Json;

namespace FoodIdeasMcpSample.Services;

/// <summary>
/// Service for interacting with TheMealDB API to find food ideas and recipes.
/// </summary>
public class FoodIdeaService
{
    private readonly HttpClient _httpClient;
    private const string BaseUrl = "https://www.themealdb.com/api/json/v1/1";

    public FoodIdeaService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// Finds meals that contain the specified ingredients.
    /// </summary>
    /// <param name="ingredients">List of ingredients to search for</param>
    /// <returns>Dictionary of meals with their matched ingredients</returns>
    public async Task<Dictionary<string, MealSummary>> FindMealsByIngredientsAsync(IEnumerable<string> ingredients)
    {
        var allMeals = new Dictionary<string, MealSummary>();

        foreach (var ingredient in ingredients.Where(i => !string.IsNullOrWhiteSpace(i)))
        {
            try
            {
                var response = await _httpClient.GetAsync(
                    $"{BaseUrl}/filter.php?i={Uri.EscapeDataString(ingredient)}");
                
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var result = JsonSerializer.Deserialize<MealFilterResponse>(content, 
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    if (result?.Meals != null)
                    {
                        foreach (var meal in result.Meals)
                        {
                            if (!allMeals.ContainsKey(meal.IdMeal))
                            {
                                allMeals[meal.IdMeal] = new MealSummary
                                {
                                    IdMeal = meal.IdMeal,
                                    StrMeal = meal.StrMeal,
                                    StrMealThumb = meal.StrMealThumb,
                                    MatchedIngredients = new List<string> { ingredient }
                                };
                            }
                            else
                            {
                                allMeals[meal.IdMeal].MatchedIngredients.Add(ingredient);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Log error but continue with other ingredients
                Console.Error.WriteLine($"Error fetching meals for ingredient '{ingredient}': {ex.Message}");
            }
        }

        return allMeals;
    }

    /// <summary>
    /// Gets detailed recipe information for a specific meal by ID.
    /// </summary>
    /// <param name="mealId">The meal ID from TheMealDB</param>
    /// <returns>Detailed meal information or null if not found</returns>
    public async Task<MealDetail?> GetMealRecipeByIdAsync(string mealId)
    {
        if (string.IsNullOrWhiteSpace(mealId))
        {
            return null;
        }

        try
        {
            var response = await _httpClient.GetAsync($"{BaseUrl}/lookup.php?i={Uri.EscapeDataString(mealId)}");
            
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<MealDetailResponse>(content,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            return result?.Meals?.FirstOrDefault();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error fetching meal details for ID '{mealId}': {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Formats a list of meal summaries into a readable string.
    /// </summary>
    /// <param name="meals">List of meal summaries to format</param>
    /// <param name="totalIngredients">Total number of ingredients searched for</param>
    /// <param name="originalIngredients">Original ingredients string</param>
    /// <returns>Formatted string representation</returns>
    public static string FormatMealSummaries(IEnumerable<MealSummary> meals, int totalIngredients, string originalIngredients)
    {
        var mealList = meals.ToList();
        
        if (!mealList.Any())
        {
            return $"No meals found with the provided ingredients: {originalIngredients}";
        }

        var result = $"Found {mealList.Count} meal(s) matching your ingredients:\n\n";
        
        foreach (var meal in mealList)
        {
            var matchCount = meal.MatchedIngredients.Count;
            var matchPercentage = (matchCount * 100.0 / totalIngredients);
            
            result += $"• {meal.StrMeal}\n";
            result += $"  ID: {meal.IdMeal}\n";
            result += $"  Matched Ingredients ({matchCount}/{totalIngredients} = {matchPercentage:F0}%): {string.Join(", ", meal.MatchedIngredients)}\n";
            result += $"  Thumbnail: {meal.StrMealThumb}\n";
            result += $"  Get full recipe: https://www.themealdb.com/meal/{meal.IdMeal}\n\n";
        }

        result += $"\nNote: These meals contain at least one of your ingredients. ";
        result += $"You may need additional ingredients to complete the recipes. ";
        result += $"Use the meal ID to get full recipe details.";

        return result;
    }

    /// <summary>
    /// Formats detailed meal information into a readable string.
    /// </summary>
    /// <param name="meal">Meal detail to format</param>
    /// <returns>Formatted string representation</returns>
    public static string FormatMealDetail(MealDetail meal)
    {
        var output = $"Recipe: {meal.StrMeal}\n";
        output += $"Category: {meal.StrCategory}\n";
        output += $"Area: {meal.StrArea}\n";
        output += $"Thumbnail: {meal.StrMealThumb}\n\n";

        output += "Ingredients:\n";
        for (int i = 1; i <= 20; i++)
        {
            var ingredient = GetPropertyValue(meal, $"StrIngredient{i}");
            var measure = GetPropertyValue(meal, $"StrMeasure{i}");
            
            if (!string.IsNullOrWhiteSpace(ingredient))
            {
                output += $"  • {measure?.Trim()} {ingredient.Trim()}\n";
            }
        }

        output += $"\nInstructions:\n{meal.StrInstructions}\n";
        
        if (!string.IsNullOrWhiteSpace(meal.StrYoutube))
        {
            output += $"\nVideo Tutorial: {meal.StrYoutube}\n";
        }

        return output;
    }

    private static string? GetPropertyValue(object obj, string propertyName)
    {
        var property = obj.GetType().GetProperty(propertyName);
        return property?.GetValue(obj)?.ToString();
    }
}

// Data models
public class MealFilterResponse
{
    public List<MealBasic>? Meals { get; set; }
}

public class MealBasic
{
    public string StrMeal { get; set; } = string.Empty;
    public string StrMealThumb { get; set; } = string.Empty;
    public string IdMeal { get; set; } = string.Empty;
}

public class MealSummary
{
    public string IdMeal { get; set; } = string.Empty;
    public string StrMeal { get; set; } = string.Empty;
    public string StrMealThumb { get; set; } = string.Empty;
    public List<string> MatchedIngredients { get; set; } = new();
}

public class MealDetailResponse
{
    public List<MealDetail>? Meals { get; set; }
}

public class MealDetail
{
    public string StrMeal { get; set; } = string.Empty;
    public string StrCategory { get; set; } = string.Empty;
    public string StrArea { get; set; } = string.Empty;
    public string StrInstructions { get; set; } = string.Empty;
    public string StrMealThumb { get; set; } = string.Empty;
    public string? StrYoutube { get; set; }
    
    // Ingredients (1-20)
    public string? StrIngredient1 { get; set; }
    public string? StrIngredient2 { get; set; }
    public string? StrIngredient3 { get; set; }
    public string? StrIngredient4 { get; set; }
    public string? StrIngredient5 { get; set; }
    public string? StrIngredient6 { get; set; }
    public string? StrIngredient7 { get; set; }
    public string? StrIngredient8 { get; set; }
    public string? StrIngredient9 { get; set; }
    public string? StrIngredient10 { get; set; }
    public string? StrIngredient11 { get; set; }
    public string? StrIngredient12 { get; set; }
    public string? StrIngredient13 { get; set; }
    public string? StrIngredient14 { get; set; }
    public string? StrIngredient15 { get; set; }
    public string? StrIngredient16 { get; set; }
    public string? StrIngredient17 { get; set; }
    public string? StrIngredient18 { get; set; }
    public string? StrIngredient19 { get; set; }
    public string? StrIngredient20 { get; set; }
    
    // Measures (1-20)
    public string? StrMeasure1 { get; set; }
    public string? StrMeasure2 { get; set; }
    public string? StrMeasure3 { get; set; }
    public string? StrMeasure4 { get; set; }
    public string? StrMeasure5 { get; set; }
    public string? StrMeasure6 { get; set; }
    public string? StrMeasure7 { get; set; }
    public string? StrMeasure8 { get; set; }
    public string? StrMeasure9 { get; set; }
    public string? StrMeasure10 { get; set; }
    public string? StrMeasure11 { get; set; }
    public string? StrMeasure12 { get; set; }
    public string? StrMeasure13 { get; set; }
    public string? StrMeasure14 { get; set; }
    public string? StrMeasure15 { get; set; }
    public string? StrMeasure16 { get; set; }
    public string? StrMeasure17 { get; set; }
    public string? StrMeasure18 { get; set; }
    public string? StrMeasure19 { get; set; }
    public string? StrMeasure20 { get; set; }
}