using System.Collections.Generic;
using System.Linq;
using GameResources.Factory;
using Machines.Data;
using UnityEngine;

namespace Machines.Behaviour
{
    [CreateAssetMenu(menuName = "Recipe/Recipe Handler", order = 0)]
    public class RecipeHandler : ScriptableObject
    {
        [SerializeField] private List<RecipeData> recipeData;
        public IReadOnlyList<RecipeData> AllRecipes => recipeData;

        public RecipeHandler(List<RecipeData> recipeData)
        {
            this.recipeData = recipeData;
        }


        /// <summary>
        /// Create the output for the recipe, reduce the stack qty
        /// </summary>
        /// <param name="recipe"></param>
        /// <param name="inputConnectors"></param>
        /// <returns></returns>
        public FactoryItem MakeRecipe(RecipeData recipe, List<Connectors> inputConnectors)
        {
            if (recipe == null) return null;
            
            foreach (var ingredient in recipe.ingredients)
            {
                foreach (var connector in inputConnectors)
                {
                    if (connector.Stack.Type != null
                        && connector.Stack.Type.GetItemData() == ingredient.item.GetItemData())
                    {
                        connector.Remove(ingredient.qty);
                        break;
                    }
                }
            }
    
            return recipe.output.item;
        }

        /// <summary>
        /// Check if the machine has a valid recipe
        /// </summary>
        /// <param name="inputConnectors"></param>
        /// <returns></returns>
        public RecipeData HasValidRecipe(List<Connectors> inputConnectors)
        {
            return recipeData.FirstOrDefault(recipe => RecipeIsSatisfied(recipe, inputConnectors));
        }

        private bool RecipeIsSatisfied(RecipeData recipe, List<Connectors> connectors)
        {
            foreach (var ingredient in recipe.ingredients)
            {
                bool found = false;
                
                foreach (var connector in connectors)
                {
                    var stack = connector.Stack;
                    if (stack.Type != null
                        && stack.Type.GetItemData() == ingredient.item.GetItemData()
                        && stack.Quantity >= ingredient.qty)
                    {
                        found = true;
                        break;
                    }
                }
                
                if (!found) return false;
            }
            return true;
        }
    }
}