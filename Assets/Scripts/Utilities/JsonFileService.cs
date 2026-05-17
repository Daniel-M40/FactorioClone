using System;
using System.IO;
using UnityEngine;

namespace Utilities
{
public interface IFileService
    {
        T Load<T>(string filePath);
        void Save<T>(T data, string filePath);
        bool Exists(string filePath);
        bool Delete(string filePath);
    }

    public class JsonFileService : IFileService
    {
        public T Load<T>(string filePath)
        {
            if (!File.Exists(filePath))
                return default;

            var data = default(T);

            try
            {
                var json = File.ReadAllText(filePath);

                if (!string.IsNullOrEmpty(json)) data = JsonUtility.FromJson<T>(json);
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to load file '{filePath}' for {typeof(T)}: {e.Message}");
            }

            return data;
        }

        public void Save<T>(T data, string filePath)
        {
            //serialise save data
            var json = JsonUtility.ToJson(data, true);


            //save data to file
            try
            {
                File.WriteAllText(filePath, json);
                Debug.Log($"File saved successfully to {filePath}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to save file at: {filePath}: {ex.Message}");
            }
        }

        public bool Exists(string filePath)
        {
            return File.Exists(filePath);
        }

        public bool Delete(string filePath)
        {
            if (!Exists(filePath))
            {
                Debug.LogWarning($"File '{filePath}' does not exist at {filePath}");
                return false;
            }

            // Delete file
            try
            {
                File.Delete(filePath);

                Debug.Log($"File '{filePath}' deleted successfully");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to delete file '{filePath}': {e.Message}");
                return false;
            }
        }
    }
}