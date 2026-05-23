using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using V_CoachBoard.Models;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace V_CoachBoard.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly string _connectionString;

        public HomeController(ILogger<HomeController> logger, IConfiguration configuration)
        {
            _logger = logger;
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            
            // 調試：檢查連接字串是否正確載入
           // 調試：檢查連接字串是否正確載入
        _logger.LogInformation($"連接字串: {_connectionString}");

        if (string.IsNullOrEmpty(_connectionString))
        {
            _logger.LogError("連接字串為空或null");
            throw new InvalidOperationException("資料庫連接字串未設定");
        }
        }

        public IActionResult Index()
        {
            return RedirectToAction("Index", "Board");
        }
        
        public IActionResult Half()
        {
            return View();
        }
        
        public IActionResult Privacy()
        {
            return View();
        }
        
        public IActionResult Login()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        [HttpPost]
        public IActionResult Login([FromBody] JsonElement data)
        {
            try
            {
                if (data.TryGetProperty("username", out JsonElement usernameElement) &&
                    data.TryGetProperty("password", out JsonElement passwordElement))
                {
                    string username = usernameElement.GetString();
                    string password = passwordElement.GetString();
                    
                    if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                    {
                        return BadRequest("用戶名和密碼不能為空");
                    }

                    // 調試：記錄嘗試登入的用戶
                    _logger.LogInformation($"用戶嘗試登入: {username}");

                    // 驗證用戶資訊
                    if (ValidateUser(username, password))
                    {
                        // 設定 Session
                        HttpContext.Session.SetString("IsLoggedIn", "true");
                        HttpContext.Session.SetString("Username", username);
                        
                        _logger.LogInformation($"用戶登入成功: {username}");
                        return Ok();
                    }
                    else
                    {
                        _logger.LogWarning($"用戶登入失敗: {username}");
                        return BadRequest("用戶名或密碼錯誤");
                    }
                }
                
                return BadRequest("請求格式錯誤");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "登入過程中發生錯誤");
                return BadRequest("登入過程中發生錯誤");
            }
        }

        [HttpPost]
        public IActionResult Register([FromBody] JsonElement data)
        {
            try
            {
                if (data.TryGetProperty("username", out JsonElement usernameElement) &&
                    data.TryGetProperty("password", out JsonElement passwordElement))
                {
                    string username = usernameElement.GetString();
                    string password = passwordElement.GetString();
                    
                    if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                    {
                        return BadRequest("用戶名和密碼不能為空");
                    }

                    // 檢查用戶是否已存在
                    if (UserExists(username))
                    {
                        return BadRequest("用戶名已存在");
                    }

                    // 註冊新用戶
                    if (RegisterUser(username, password))
                    {
                        return Ok();
                    }
                    else
                    {
                        return BadRequest("註冊失敗，請重試");
                    }
                }
                
                return BadRequest("請求格式錯誤");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "註冊過程中發生錯誤");
                return BadRequest("註冊過程中發生錯誤");
            }
        }

        [HttpPost]
        public IActionResult SetLoginStatus([FromBody] JsonElement data)
        {
            if (data.TryGetProperty("username", out JsonElement usernameElement))
            {
                string username = usernameElement.GetString();
                if (!string.IsNullOrEmpty(username))
                {
                    HttpContext.Session.SetString("IsLoggedIn", "true");
                    HttpContext.Session.SetString("Username", username);
                    return Ok();
                }
            }
            return BadRequest("無效的資料");
        }

        // 驗證用戶
        private bool ValidateUser(string username, string password)
        {
            try
            {
                _logger.LogInformation($"開始驗證用戶: {username}");
                _logger.LogInformation($"密碼長度: {password?.Length}");
                
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    _logger.LogInformation("資料庫連接成功");
                    
                    // 先檢查用戶名是否存在
                    string usernameQuery = "SELECT COUNT(*) FROM dbo.users WHERE username = @username";
                    using (var usernameCommand = new SqlCommand(usernameQuery, connection))
                    {
                        usernameCommand.Parameters.AddWithValue("@username", username);
                        int usernameCount = (int)usernameCommand.ExecuteScalar();
                        _logger.LogInformation($"用戶名 '{username}' 存在數量: {usernameCount}");
                    }
                    
                    // 直接比對明文密碼
                    string query = "SELECT COUNT(*) FROM dbo.users WHERE username = @username AND password = @password";
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@username", username);
                        command.Parameters.AddWithValue("@password", password);
                        
                        int count = (int)command.ExecuteScalar();
                        _logger.LogInformation($"用戶名密碼匹配結果: {count}");
                        return count > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "驗證用戶時發生錯誤");
                return false;
            }
        }

        // 註冊新用戶（明文密碼）
        private bool RegisterUser(string username, string password)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    
                    // 直接儲存明文密碼
                    string query = "INSERT INTO dbo.users (username, password) VALUES (@username, @password)";
                    
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@username", username);
                        command.Parameters.AddWithValue("@password", password);
                        
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "註冊用戶時發生錯誤");
                return false;
            }
        }
        // 檢查用戶是否存在
        private bool UserExists(string username)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    
                    string query = "SELECT COUNT(*) FROM dbo.users WHERE username = @username";
                    
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@username", username);
                        
                        int count = (int)command.ExecuteScalar();
                        return count > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "檢查用戶存在時發生錯誤");
                return true;
            }
        }
        public IActionResult Logout()
        {
            // 清除 Session
            HttpContext.Session.Clear();
            
            // 重定向到登入頁面
            return RedirectToAction("Login", "Home");
        }

    }
}