const express = require('express');
const sql = require('mssql');
const bcrypt = require('bcrypt');
const cors = require('cors');
const app = express();

app.use(cors({
    origin: 'http://localhost:5131',
    methods: ['GET', 'POST'],
    credentials: true
}));
app.use(express.json());

const config = {
    server: "localhost", // 或你的 SQL Server 實例名稱
    authentication: {
        type: "default",
        options: {
            userName: "sa",
            password: "Bb123950603."
        }
    },
    options: {
        encrypt: false,
        trustServerCertificate: true,
        database: "volleyball_tactics",
        port: 1433
    }
};



// 測試資料庫連接
async function testDatabaseConnection() {
    try {
        let pool = await sql.connect(config);
        console.log('Connected to SQL Server');
        
        // 測試查詢
        const result = await pool.request().query('SELECT 1 AS test');
        console.log('Test query result:', result.recordset);
        
        // 關閉連接
        await pool.close();
    } catch (err) {
        console.error('Database connection failed:', err);
    }
}

// 呼叫測試函數
testDatabaseConnection();

// 註冊
app.post('/register', async (req, res) => {
    const { username, password } = req.body;
    const hashedPassword = await bcrypt.hash(password, 10);
    
    try {
        let pool = await sql.connect(config);
        await pool.request()
            .input('username', sql.NVarChar, username)
            .input('password', sql.NVarChar, hashedPassword)
            .query('INSERT INTO users (username, password) VALUES (@username, @password)');
        res.status(201).send('User registered');
    } catch (err) {
        res.status(500).send(err);
    }
});

// 登入
app.post('/login', async (req, res) => {
    const { username, password } = req.body;
    
    try {
        let pool = await sql.connect(config);
        const result = await pool.request()
            .input('username', sql.NVarChar, username)
            .query('SELECT * FROM users WHERE username = @username');
        
        if (result.recordset.length === 0) return res.status(401).send('User not found');
        
        const user = result.recordset[0];
        const match = await bcrypt.compare(password, user.password);
        if (!match) return res.status(401).send('Invalid password');
        
        res.send('Login successful');
    } catch (err) {
        res.status(500).send(err);
    }
});

app.listen(3000, () => {
    console.log('Server running on port 3000');
});