using System;
using System.Collections.Generic;
using System.IO; // Добавлено для работы с файлами
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace AgentChain
{
    public class ChatRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = "qwen2.5:1.5b";

        [JsonPropertyName("messages")]
        public List<Message> Messages { get; set; } = new List<Message>();

        [JsonPropertyName("stream")]
        public bool Stream { get; set; } = false;
    }

    public class Message
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } = "user";

        [JsonPropertyName("content")]
        public string Content { get; set; } = "";
    }

    public class ChatResponse
    {
        [JsonPropertyName("message")]
        public Message Message { get; set; } = new Message();
    }

    // --- 2. Класс-обёртка для вызова Ollama ---
    public class OllamaClient
    {
        private readonly HttpClient _httpClient;
        private readonly string _endpoint = "http://localhost:11434/api/chat";

        public OllamaClient()
        {
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromMinutes(5); // Даём модели до 5 минут на ответ
        }

        public async Task<string> AskAsync(string modelName, string systemPrompt, string userPrompt)
        {
            try
            {
                var request = new ChatRequest
                {
                    Model = modelName,
                    Messages = new List<Message>
                    {
                        new Message { Role = "system", Content = systemPrompt },
                        new Message { Role = "user", Content = userPrompt }
                    }
                };

                var json = JsonSerializer.Serialize(request);
                var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

                Console.WriteLine($" Отправляю запрос '{modelName}' ");

                var response = await _httpClient.PostAsync(_endpoint, content);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    return $" HTTP ошибка {(int)response.StatusCode}: {errorContent}";
                }

                var responseString = await response.Content.ReadAsStringAsync();
                var chatResponse = JsonSerializer.Deserialize<ChatResponse>(
                    responseString,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                return chatResponse?.Message?.Content ?? " ERR пустой ответ ";
            }
            catch (TaskCanceledException)
            {
                return " ERR infinity limit time ";
            }
            catch (HttpRequestException ex)
            {
                return $" ERR connect {ex.Message}\n" +
                       $" pls ollama serve ";
            }
            catch (Exception ex)
            {
                return $" ERR {ex.Message}";
            }
        }
    }

    // --- 3. Главная логика цепочки ---
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Loading  \n");
            var ollama = new OllamaClient();

            // --- 1. Чтение rawInput из одноимённого файла ---
            string rawInputFilePath = "rawInput.txt";
            string rawInput;

            if (!File.Exists(rawInputFilePath))
            {
                // Если файла нет, создаем его с базовым текстом-подсказкой
                string defaultContent = "Введите сюда исходный текст для обработки";
                File.WriteAllText(rawInputFilePath, defaultContent, System.Text.Encoding.UTF8);
                rawInput = defaultContent;
                Console.WriteLine($"Файл '{rawInputFilePath}' не найден и был создан с базовым текстом.");
            }
            else
            {
                // Если файл есть, просто читаем его содержимое
                rawInput = File.ReadAllText(rawInputFilePath, System.Text.Encoding.UTF8);
            }

            // АГЕНТ 1: Сжиматель
            Console.WriteLine("Zipping Compare");
            //Фильтры 
            string prompt1System = "Ты эксперт по сжатию текста. Выдели только факты: бюджеты, сроки, имена, задачи. Убери всю воду и эмоции. Формат: маркированный список.";
            string compressed = await ollama.AskAsync("qwen2.5:1.5b", prompt1System, rawInput);
            Console.WriteLine($"Return zipping \n{compressed}\n");

            // АГЕНТ 2: Мыслитель
            Console.WriteLine("Deduction excavator");
            //Фильтры
            string prompt2System = "распиши максимально подробно";
            string expertPlan = await ollama.AskAsync("qwen2.5:1.5b", prompt2System, compressed);
            Console.WriteLine($"[Результат Агента 2]:\n{expertPlan}\n");

            // АГЕНТ 3: Сжиматель
            Console.WriteLine("Zipping Compare");
            string prompt3System = "Ты эксперт по сжатию текста. Выдели только факты: бюджеты, сроки, имена, задачи. Убери всю воду и эмоции. Формат: маркированный список.";
            string finalResult = await ollama.AskAsync("qwen2.5:1.5b", prompt3System, expertPlan);

            Console.WriteLine("Return zipping ");
            Console.WriteLine(new string('-', 40));
            Console.WriteLine(finalResult);
            Console.WriteLine(new string('-', 40));

            // --- 2. Запись финального результата в файл 'вывод.txt' ---
            string outputFilePath = "вывод.txt";
            // Метод WriteAllText автоматически создаст файл, если его нет, или перезапишет, если он есть
            File.WriteAllText(outputFilePath, finalResult, System.Text.Encoding.UTF8);
            Console.WriteLine($"\nРезультат успешно записан в файл '{outputFilePath}'");

            Console.WriteLine("\n escape");
            Console.ReadKey();
        }
    }
}
//using System;
//using System.Collections.Generic;
//using System.Net.Http;
//using System.Text.Json;
//using System.Text.Json.Serialization;
//using System.Threading.Tasks;

//namespace AgentChain
//{
//    public class ChatRequest
//    {
//        [JsonPropertyName("model")]
//        public string Model { get; set; } = "qwen2.5:1.5b";

//        [JsonPropertyName("messages")]
//        public List<Message> Messages { get; set; } = new List<Message>();

//        [JsonPropertyName("stream")]
//        public bool Stream { get; set; } = false;
//    }

//    public class Message
//    {
//        [JsonPropertyName("role")]
//        public string Role { get; set; } = "user";

//        [JsonPropertyName("content")]
//        public string Content { get; set; } = "";
//    }

//    public class ChatResponse
//    {
//        [JsonPropertyName("message")]
//        public Message Message { get; set; } = new Message();
//    }

//    // --- 2. Класс-обёртка для вызова Ollama ---
//    public class OllamaClient
//    {
//        private readonly HttpClient _httpClient;
//        private readonly string _endpoint = "http://localhost:11434/api/chat";

//        public OllamaClient()
//        {
//            _httpClient = new HttpClient();
//            _httpClient.Timeout = TimeSpan.FromMinutes(5); // Даём модели до 5 минут на ответ
//        }

//        public async Task<string> AskAsync(string modelName, string systemPrompt, string userPrompt)
//        {
//            try
//            {
//                var request = new ChatRequest
//                {
//                    Model = modelName,
//                    Messages = new List<Message>
//                    {
//                        new Message { Role = "system", Content = systemPrompt },
//                        new Message { Role = "user", Content = userPrompt }
//                    }
//                };

//                var json = JsonSerializer.Serialize(request);
//                var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

//                Console.WriteLine($" Отправляю запрос '{modelName}' ");

//                var response = await _httpClient.PostAsync(_endpoint, content);

//                if (!response.IsSuccessStatusCode)
//                {
//                    var errorContent = await response.Content.ReadAsStringAsync();
//                    return $" HTTP ошибка {(int)response.StatusCode}: {errorContent}";
//                }

//                var responseString = await response.Content.ReadAsStringAsync();
//                var chatResponse = JsonSerializer.Deserialize<ChatResponse>(
//                    responseString,
//                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

//                return chatResponse?.Message?.Content ?? " ERR пустой ответ ";
//            }
//            catch (TaskCanceledException)
//            {
//                return " ERR infinity limit time ";
//            }
//            catch (HttpRequestException ex)
//            {
//                return $" ERR connect {ex.Message}\n" +
//                       $" pls ollama serve ";
//            }
//            catch (Exception ex)
//            {
//                return $" ERR {ex.Message}";
//            }
//        }
//    }

//    // --- 3. Главная логика цепочки ---
//    class Program
//    {
//        static async Task Main(string[] args)
//        {
//            Console.WriteLine("Loading  \n");
//            var ollama = new OllamaClient();

//            // ВВодная информация в идеале в будущем переделать способ её ввода
//            string rawInput = @"
//                привет
//            ";

//            // АГЕНТ 1: Сжиматель
//            Console.WriteLine("Zipping Compare");
//            //Фильтры 
//            string prompt1System = "Ты эксперт по сжатию текста. Выдели только факты: бюджеты, сроки, имена, задачи. Убери всю воду и эмоции. Формат: маркированный список.";
//            string compressed = await ollama.AskAsync("qwen2.5:1.5b", prompt1System, rawInput);
//            Console.WriteLine($"Return zipping \n{compressed}\n");

//            // АГЕНТ 2: Мыслитель
//            Console.WriteLine("Deduction excavator");
//            //Фильтры
//            // желательно результат вывести в файл и добавить функцию стирания файла
//            string prompt2System = "распиши максимально подробно";
//            string expertPlan = await ollama.AskAsync("qwen2.5:1.5b", prompt2System, compressed);
//            Console.WriteLine($"[Результат Агента 2]:\n{expertPlan}\n");

//            // АГЕНТ 3: Сжиматель
//            Console.WriteLine("Zipping Compare");
//            string prompt3System = "Ты эксперт по сжатию текста. Выдели только факты: бюджеты, сроки, имена, задачи. Убери всю воду и эмоции. Формат: маркированный список.";
//            string finalResult = await ollama.AskAsync("qwen2.5:1.5b", prompt3System, expertPlan);

//            Console.WriteLine("Return zipping ");
//            Console.WriteLine(new string('-', 40));
//            Console.WriteLine(finalResult);
//            Console.WriteLine(new string('-', 40));

//            Console.WriteLine("\n escape");
//            Console.ReadKey();
//        }
//    }
//}