using System.Collections.Generic;
using Machines.Data;
using UnityEngine.UIElements;

namespace UI_Toolkit.MainGameUI.RecipePanelUI
{
    public class RecipePanel
    {
        private readonly VisualElement _panel;
        private readonly VisualElement _listContainer;

        private bool _isVisible;

        public RecipePanel(VisualElement root)
        {
            _panel = root.Q<VisualElement>("RecipePanel");
            _listContainer = root.Q<VisualElement>("RecipeListContainer");
            _panel.style.display = DisplayStyle.None;

            var toggleBtn = root.Q<Button>("RecipeToggleBtn");
            toggleBtn.clicked += Toggle;
        }

        public void Build(IReadOnlyList<RecipeData> recipes)
        {
            _listContainer.Clear();

            for (int i = 0; i < recipes.Count; i++)
            {
                var row = CreateRecipeRow(recipes[i]);
                _listContainer.Add(row);
            }
        }

        public void Toggle()
        {
            _isVisible = !_isVisible;
            _panel.style.display = _isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private VisualElement CreateRecipeRow(RecipeData recipe)
        {
            var row = new VisualElement();
            row.AddToClassList("recipe-row");

            // Inputs
            for (int i = 0; i < recipe.ingredients.Count; i++)
            {
                var ingredient = recipe.ingredients[i];

                if (i > 0)
                {
                    var plus = new Label("+");
                    plus.AddToClassList("recipe-operator");
                    row.Add(plus);
                }

                var inputLabel = new Label($"{ingredient.qty}x {ingredient.item.name}");
                inputLabel.AddToClassList("recipe-ingredient");
                row.Add(inputLabel);
            }

            // Arrow
            var arrow = new Label("\u2192");
            arrow.AddToClassList("recipe-arrow");
            row.Add(arrow);

            // Output
            var outputLabel = new Label($"{recipe.output.qty}x {recipe.output.item.name}");
            outputLabel.AddToClassList("recipe-output");
            row.Add(outputLabel);

            return row;
        }
    }
}