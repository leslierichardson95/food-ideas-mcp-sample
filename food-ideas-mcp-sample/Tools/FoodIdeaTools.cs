using System.ComponentModel;
using ModelContextProtocol.Server;
using FoodIdeasMcpSample.Services;

/// <summary>
/// MCP tools for finding food ideas based on available ingredients.
/// </summary>
internal class FoodIdeaTools
{
    private readonly FoodIdeaService _foodIdeaService;

    public FoodIdeaTools(FoodIdeaService foodIdeaService)
    {
        _foodIdeaService = foodIdeaService;
    }

    [McpServerTool]
    [Description("Find up to 10 possible food dishes you can make based on ingredients you have available. Returns meal names, IDs, and thumbnail images.")]
    public async Task<string> FindMealsByIngredients(
        [Description("Comma-separated list of ingredients you have available (e.g., 'chicken, garlic, tomato')")] 
        string ingredients)
    {
        if (string.IsNullOrWhiteSpace(ingredients))
        {
            return "Please provide at least one ingredient.";
        }

        // Split ingredients and trim whitespace
        var ingredientList = ingredients.Split(',')
            .Select(i => i.Trim())
            .Where(i => !string.IsNullOrEmpty(i))
            .ToList();

        if (!ingredientList.Any())
        {
            return "Please provide at least one valid ingredient.";
        }

        // Use the service to find meals
        var allMeals = await _foodIdeaService.FindMealsByIngredientsAsync(ingredientList);

        if (!allMeals.Any())
        {
            return $"No meals found with the provided ingredients: {ingredients}";
        }

        // Sort by number of matched ingredients (descending) and take top 10
        var topMeals = allMeals.Values
            .OrderByDescending(m => m.MatchedIngredients.Count)
            .Take(10)
            .ToList();

        return FoodIdeaService.FormatMealSummaries(topMeals, ingredientList.Count, ingredients);
    }

    [McpServerTool]
    [Description("Get detailed recipe information for a specific meal by its ID, including full ingredient list and cooking instructions.")]
    public async Task<string> GetMealRecipeById(
        [Description("The meal ID from TheMealDB (e.g., '52772')")] 
        string mealId)
    {
        if (string.IsNullOrWhiteSpace(mealId))
        {
            return "Please provide a valid meal ID.";
        }

        var meal = await _foodIdeaService.GetMealRecipeByIdAsync(mealId);
        
        if (meal == null)
        {
            return $"No meal found with ID: {mealId}";
        }

        return FoodIdeaService.FormatMealDetail(meal);
    }
}
