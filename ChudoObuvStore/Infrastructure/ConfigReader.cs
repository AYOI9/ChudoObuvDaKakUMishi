using System.IO;
using System.Text.Json;

namespace ChudoObuvStore.Infrastructure
{
    public static class ConfigReader
    {
        private sealed class AppSettingsData
        {
            public string ConnectionString { get; set; } = string.Empty;
        }

        public static string GetConnectionString()
        {
            string configPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (!File.Exists(configPath))
            {
                throw new FileNotFoundException("Не найден файл настроек appsettings.json рядом с приложением.");
            }

            string jsonText = File.ReadAllText(configPath);
            AppSettingsData? parsedData = JsonSerializer.Deserialize<AppSettingsData>(jsonText);
            if (parsedData == null || string.IsNullOrWhiteSpace(parsedData.ConnectionString))
            {
                throw new InvalidOperationException("В файле appsettings.json отсутствует строка подключения ConnectionString.");
            }

            return parsedData.ConnectionString;
        }
    }
}
