using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Text.Json;

namespace V_CoachBoard.Controllers
{
    public class BoardController : Controller
    {
        private readonly string _connectionString;

        public BoardController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        public IActionResult Index()
        {
            var isLoggedIn = HttpContext.Session.GetString("IsLoggedIn") == "true";
            
            if (!isLoggedIn)
            {
                return RedirectToAction("Login", "Home");
            }

            var username = HttpContext.Session.GetString("Username");
            ViewBag.Username = username;

            return View();
        }

        public IActionResult TacticsBoard()
        {
            var isLoggedIn = HttpContext.Session.GetString("IsLoggedIn") == "true";
            
            if (!isLoggedIn)
            {
                return RedirectToAction("Login", "Home");
            }

            var username = HttpContext.Session.GetString("Username");
            ViewBag.Username = username;

            return View();
        }

        [HttpPost]
        public IActionResult SaveTactics([FromBody] JsonElement data)
        {
            try
            {
                var isLoggedIn = HttpContext.Session.GetString("IsLoggedIn") == "true";
                if (!isLoggedIn)
                {
                    return Json(new { success = false, message = "未登入" });
                }

                var username = HttpContext.Session.GetString("Username");
                
                // 檢查接收到的參數
                Console.WriteLine("接收到的 JSON: " + data.GetRawText());
                
                // 支援新舊兩種參數格式
                string tacticsName = "";
                JsonElement formationElement;
                
                // 嘗試新格式
                if (data.TryGetProperty("tacticsName", out JsonElement nameElement) &&
                    data.TryGetProperty("formationData", out formationElement))
                {
                    tacticsName = nameElement.GetString();
                }
                // 嘗試舊格式
                else if (data.TryGetProperty("title", out JsonElement titleElement) &&
                         data.TryGetProperty("tactics", out formationElement))
                {
                    tacticsName = titleElement.GetString();
                }
                else
                {
                    Console.WriteLine("資料格式錯誤 - 缺少必要參數");
                    return Json(new { success = false, message = "資料格式錯誤 - 缺少必要參數" });
                }
                
                string description = data.TryGetProperty("description", out JsonElement descElement) 
                    ? descElement.GetString() : "";
                string formationData = formationElement.GetRawText();
                
                Console.WriteLine($"戰術名稱: {tacticsName}");
                Console.WriteLine($"描述: {description}");
                Console.WriteLine($"陣型數據: {formationData}");
                
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    
                    // 查詢 user_id
                    int userId = 0;
                    string getUserIdQuery = "SELECT id FROM dbo.users WHERE username = @username";
                    using (var getUserIdCommand = new SqlCommand(getUserIdQuery, connection))
                    {
                        getUserIdCommand.Parameters.AddWithValue("@username", username);
                        var result = getUserIdCommand.ExecuteScalar();
                        if (result != null)
                        {
                            userId = Convert.ToInt32(result);
                            Console.WriteLine($"找到用戶ID: {userId}");
                        }
                        else
                        {
                            Console.WriteLine("找不到用戶");
                            return Json(new { success = false, message = "找不到用戶資料" });
                        }
                    }
                    
                    // 使用 MERGE 語句：存在則更新，不存在則插入
                    string mergeQuery = @"
                        MERGE dbo.tactics AS target
                        USING (SELECT @user_id AS user_id, @tactics_name AS tactics_name) AS source
                        ON target.user_id = source.user_id AND target.tactics_name = source.tactics_name
                        WHEN MATCHED THEN
                            UPDATE SET 
                                description = @description,
                                formation_data = @formation_data,
                                updated_at = GETDATE()
                        WHEN NOT MATCHED THEN
                            INSERT (user_id, tactics_name, description, formation_data)
                            VALUES (@user_id, @tactics_name, @description, @formation_data);";
                    
                    using (var command = new SqlCommand(mergeQuery, connection))
                    {
                        command.Parameters.AddWithValue("@user_id", userId);
                        command.Parameters.AddWithValue("@tactics_name", tacticsName);
                        command.Parameters.AddWithValue("@description", description ?? "");
                        command.Parameters.AddWithValue("@formation_data", formationData);
                        
                        int rowsAffected = command.ExecuteNonQuery();
                        Console.WriteLine($"影響的行數: {rowsAffected}");
                    }
                }
                
                return Json(new { success = true, message = "戰術已保存成功" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"保存錯誤: {ex.Message}");
                Console.WriteLine($"堆疊追蹤: {ex.StackTrace}");
                return Json(new { success = false, message = $"保存失敗：{ex.Message}" });
            }
        }

    [HttpGet]
public IActionResult GetTacticsList()
{
    try
    {
        var isLoggedIn = HttpContext.Session.GetString("IsLoggedIn") == "true";
        if (!isLoggedIn)
        {
            return Json(new { success = false, message = "未登入" });
        }

        var username = HttpContext.Session.GetString("Username");
        var tacticsList = new List<object>();

        Console.WriteLine($"正在查詢用戶 {username} 的戰術列表");

        using (var connection = new SqlConnection(_connectionString))
        {
            connection.Open();
            
            // 查詢 user_id
            int userId = 0;
            string getUserIdQuery = "SELECT id FROM dbo.users WHERE username = @username";
            using (var getUserIdCommand = new SqlCommand(getUserIdQuery, connection))
            {
                getUserIdCommand.Parameters.AddWithValue("@username", username);
                var result = getUserIdCommand.ExecuteScalar();
                if (result != null)
                {
                    userId = Convert.ToInt32(result);
                    Console.WriteLine($"找到用戶ID: {userId}");
                }
                else
                {
                    Console.WriteLine("找不到用戶");
                    return Json(new { success = false, message = "找不到用戶資料" });
                }
            }
            
            // 檢查資料表中是否有資料
            string countQuery = "SELECT COUNT(*) FROM dbo.tactics WHERE user_id = @user_id";
            using (var countCommand = new SqlCommand(countQuery, connection))
            {
                countCommand.Parameters.AddWithValue("@user_id", userId);
                int totalCount = (int)countCommand.ExecuteScalar();
                Console.WriteLine($"用戶 {userId} 總共有 {totalCount} 個戰術");
            }
            
            // 簡化查詢，只查詢基本欄位
            string query = "SELECT tactics_name, description, created_at FROM dbo.tactics WHERE user_id = @user_id ORDER BY created_at DESC";
            
            using (var command = new SqlCommand(query, connection))
            {
                command.Parameters.AddWithValue("@user_id", userId);
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var tacticsName = reader["tactics_name"]?.ToString() ?? "未命名";
                        var description = reader["description"]?.ToString() ?? "";
                        var createdAt = reader["created_at"];
                        
                        Console.WriteLine($"讀取到戰術: {tacticsName}, 描述: {description}");
                        
                        tacticsList.Add(new { 
                            name = tacticsName,
                            title = tacticsName,  // 加入 title 屬性作為備用
                            description = description,
                            createdAt = createdAt
                        });
                    }
                }
            }
        }
        
        Console.WriteLine($"返回 {tacticsList.Count} 個戰術");
        return Json(tacticsList);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"查詢戰術列表錯誤: {ex.Message}");
        return Json(new { success = false, message = $"讀取失敗：{ex.Message}" });
    }
}

    [HttpGet]
public IActionResult LoadTactics(string tacticsName)
{
    try
    {
        // 檢查戰術名稱是否為空
        if (string.IsNullOrWhiteSpace(tacticsName))
        {
            Console.WriteLine("戰術名稱為空");
            return Json(new { success = false, message = "戰術名稱不能為空" });
        }

        var isLoggedIn = HttpContext.Session.GetString("IsLoggedIn") == "true";
        if (!isLoggedIn)
        {
            return Json(new { success = false, message = "未登入" });
        }

        var username = HttpContext.Session.GetString("Username");
        Console.WriteLine($"載入戰術: {tacticsName}, 用戶: {username}");

        using (var connection = new SqlConnection(_connectionString))
        {
            connection.Open();
            
            // 查詢 user_id
            int userId = 0;
            string getUserIdQuery = "SELECT id FROM dbo.users WHERE username = @username";
            using (var getUserIdCommand = new SqlCommand(getUserIdQuery, connection))
            {
                getUserIdCommand.Parameters.AddWithValue("@username", username);
                var result = getUserIdCommand.ExecuteScalar();
                if (result != null)
                {
                    userId = Convert.ToInt32(result);
                    Console.WriteLine($"找到用戶ID: {userId}");
                }
                else
                {
                    Console.WriteLine("找不到用戶");
                    return Json(new { success = false, message = "找不到用戶資料" });
                }
            }
            
            // 修正的查詢語句
            string query = "SELECT formation_data, description FROM dbo.tactics WHERE user_id = @user_id AND tactics_name = @tactics_name";
            
            using (var command = new SqlCommand(query, connection))
            {
                command.Parameters.AddWithValue("@user_id", userId);
                command.Parameters.AddWithValue("@tactics_name", tacticsName);
                
                Console.WriteLine($"執行查詢: user_id={userId}, tactics_name='{tacticsName}'");
                
                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        var formationData = reader["formation_data"].ToString();
                        var description = reader["description"]?.ToString() ?? "";
                        
                        Console.WriteLine($"找到戰術數據: {formationData}");
                        
                        // 嘗試解析 JSON
                        try
                        {
                            var parsedData = JsonSerializer.Deserialize<object>(formationData);
                            return Json(new { 
                                success = true,
                                formationData = parsedData,
                                description = description,
                                tacticsName = tacticsName
                            });
                        }
                        catch (JsonException ex)
                        {
                            Console.WriteLine($"JSON 解析錯誤: {ex.Message}");
                            Console.WriteLine($"原始數據: {formationData}");
                            return Json(new { success = false, message = "戰術數據格式錯誤" });
                        }
                    }
                    else
                    {
                        Console.WriteLine("沒有找到對應的戰術");
                        return Json(new { success = false, message = "找不到指定戰術" });
                    }
                }
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"載入戰術錯誤: {ex.Message}");
        Console.WriteLine($"堆疊追蹤: {ex.StackTrace}");
        return Json(new { success = false, message = $"載入失敗：{ex.Message}" });
    }
}
    }
}