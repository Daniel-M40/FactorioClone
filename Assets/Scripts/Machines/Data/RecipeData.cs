using System;
using System.Collections.Generic;
using GameResources.Factory;
using UnityEngine;

namespace Machines.Data
{
    [Serializable]
    public class Recipe
    {
        public FactoryItem item;
        public int qty = 1;
    }
    
    [Serializable]
    public class RecipeData
    {
        public List<Recipe> ingredients;
        public Recipe output;
    }
}