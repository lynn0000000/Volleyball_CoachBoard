// 儲存球員資料
const editForm = document.getElementById('editForm');
editForm.addEventListener('submit', function(e) {
    e.preventDefault();
    if (!editingId) return;
    const name = document.getElementById('playerName').value;
    const number = document.getElementById('playerNumber').value;
    const position = document.getElementById('playerPosition').value;
    
    // 獲取球員在場上的座標
    const group = document.querySelector('.player-group[data-id="' + editingId + '"]');
    const rect = group.getBoundingClientRect();
    const courtRect = document.querySelector('.court-container').getBoundingClientRect();
    const x = ((rect.left - courtRect.left) / courtRect.width) * 100; // 計算 x 座標百分比
    const y = ((rect.top - courtRect.top) / courtRect.height) * 100; // 計算 y 座標百分比

    // 儲存資料到資料庫
    savePlayerData(editingId, name, number, position, x, y);
});

function savePlayerData(id, name, number, position, x, y) {
    playerData[id] = { name, number, position, x, y };
    
    // 更新畫面
    const group = document.querySelector('.player-group[data-id="' + id + '"]');
    const player = group.querySelector('.player');
    const nameDiv = group.querySelector('.player-name');
    nameDiv.textContent = name;
    player.textContent = number;

    // 這裡可以添加 AJAX 請求將資料儲存到後端
    fetch('/save-tactics', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json'
        },
        body: JSON.stringify({
            user_id: userId,               // 使用者 ID（從登入取得）
            title: title,                  // 戰術標題
            folder: folder,                // 分類資料夾
            notes: notes,                  // 備註
            player_number: number,         // 球員背號
            player_name: name,             // 球員姓名
            player_position: position,     // 球員位置
            x_coordinate: x,               // X 座標
            y_coordinate: y                // Y 座標
        })
        
    }).then(response => {
        if (response.ok) {
            console.log('Tactics saved successfully');
        } else {
            console.error('Error saving tactics');
        }
    });

    document.getElementById('editModal').style.display = 'none';
    editingId = null;
}
