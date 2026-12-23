# LoveTide｜遊戲機制與 AI 協作指南

本檔放在 `docs/` 的上一層，供企劃、編劇、程式與測試共同查閱。接手時先確認目標分支、場景和玩家行動，再讀對應章節。下文的「實作」指 GitHub 原始碼可見的行為，尚未代表通過 Unity 實機驗收。「設計」指文件描述的目標。

## 1. 先辨識版本

| 分支 | Unity 版本 | 接手注意事項 |
| --- | --- | --- |
| `main` | 2019.4.39f1 | 本文程式對照基準。Unity 專案在 [LoveTide/](LoveTide/)，從 [建置場景](LoveTide/ProjectSettings/EditorBuildSettings.asset) 及 Inspector 掛載開始追。 |
| `feat/restaurant-unity-6.3` | 6000.3.26f1 | 餐廳原型另有[實作計畫](https://github.com/alals93vu6/LoveTide/blob/feat/restaurant-unity-6.3/docs/Architecture/litleGame/restaurant/餐廳第一版雛形實作計畫.md)。先確認本次任務是否針對此分支。 |

- 開啟 Unity 前先讀所在分支的 [ProjectVersion.txt](LoveTide/ProjectSettings/ProjectVersion.txt)。跨版本開啟可能改寫資產與設定。
- [2025-08-23 開發決策](docs/ProjectLogs/2025-08-23_開發策略重大調整日誌.md) 已改回以既有 `GamePlayScene` 延伸。先查 `Assets/Scripts/`，`Scripts_NEW` 與重製文件供參考。類名帶 `Test` 的腳本可能正在使用。
- 判斷「現在怎麼跑」時，查目標分支的場景引用、執行程式與資料。判斷「要做成什麼」時，依本次任務及已確認的企劃。兩者牴觸時，列出差異、受影響的事件和待決策事項，避免把文件範例寫成正式數值。
- [專案記憶](docs/project_memory.md) 與 [機制總覽](docs/GameMechanics/README.md) 適合導航。[主線整理](docs/主線總整理.md) 涉及劇透與早期事件名稱，改劇情前核對最新核准稿及該周目的角色知情範圍。

## 2. 玩家流程與資料邊界

玩家從主選單開始或讀檔，在養成場景選擇行動。行動可能直接播放日常對話、進入劇情或切換獨立玩法。結算時確認時間、角色數值、事件進度及返回場景，避免重複套用。

| 工作 | 先讀的設計 | 實作查核點 |
| --- | --- | --- |
| 開始、繼續、通關 | [主選單](docs/GameMechanics/主選單系統.md) | 三周目會影響可用功能。文件對自由模式在第三周目或通關後開放的說法有差異，需核對解鎖判定。 |
| 應對日常與外出 | [養成互動](docs/GameMechanics/養成互動系統.md) | 先判斷日期、時段、地點、同行狀態與角色數值，再確認事件是否可用。見第 3 節。 |
| 劇情、表情與轉場 | [劇情播放](docs/GameMechanics/劇情播放系統.md) | 區分劇情資產與日常表格，核對角色、台詞、背景、音效、CG 以及結束出口。見第 4 節。 |
| 釣魚 | [釣魚機制](docs/GameMechanics/小遊戲_釣魚.md) | 待機、投竿、等待、搏鬥與 QTE。分別驗證成功、失敗、取消的獎勵與返回狀態。 |
| 餐廳 | [經營設計](docs/GameMechanics/小遊戲_餐廳.md) | 俯視即時服務，玩家與工讀生分工。6.3 原型由任務板協調預約、執行、完成和取消。送單後釋放互動點，票據製作中不可重接，備妥後可由其他人送餐。 |
| 獨立互動與動畫 | [互動系統](docs/GameMechanics/成人內容系統.md) | 分開追主狀態、子狀態、輸入與動畫。檢查相斥動作、暫停、退出、數值回寫和控制權恢復。 |
| 回顧與存檔 | [CG 觀賞](docs/GameMechanics/CG觀賞系統.md) · [存檔架構](docs/Architecture/存檔系統架構.md) | 設計上圖鑑解鎖跨槽共享，養成進度依存檔槽保存。測試回放是否意外推進當前遊戲。 |

## 3. 養成事件怎麼走

以下路徑以 [GamePlay](LoveTide/Assets/Scripts/GamePlay/) 為起點。

1. [PlayerActorTest.cs](LoveTide/Assets/Scripts/GamePlay/PlayerActorTest.cs) 處理互動入口。確認本次選擇的對話編號、`SetNumerica` 參數、`timePass` 和切場鎖定。
2. [GameManagerTest.cs](LoveTide/Assets/Scripts/GamePlay/GameManagerTest.cs) 串接 `OnTalkEvent`、`TalkDownEvent` 與 `TimePassCheck`。有消耗時間的行動才推進時段，不能再從 UI 回呼多加一次。查日期事件時追 `GameEventDetected` 及其呼叫處。
3. [TimeManagerTest.cs](LoveTide/Assets/Scripts/GamePlay/TimeManagerTest.cs) 的 `DetectedDayPassed` 令天數加一、時段回到 1、星期在 1–7 循環。`VacationDetected` 檢查星期 3、4，`DetectedPeriod` 依時段是否 ≥ 7 改寫同一個 `vacation`。判斷當日排班要追最後一次寫入，不能只看旗標名稱。
4. [NumericalRecords.cs](LoveTide/Assets/Scripts/GamePlay/NumericalRecords.cs) 管理 `aDay / aWeek / aTimer`、`friendship / slutty / lust`、主線與區域進度。查 `GameDataLoad`、`GameDataSave`、`GameDataReset` 三條路徑。部分 PlayerPrefs 鍵帶槽號，`FDS_LV`、`DramaNumber` 等鍵沒有槽號，切槽時需確認重算或覆寫。

### 好感與事件編號

- `FDS_Detected` 將 `friendship` 映射到 `FDS_LV`。目前程式的五段依序為 ≤200、202–500、502–750、752–1900、≥1902。**201、501、751、1901 沒有命中分支**，可能沿用先前值。這是待核對的邊界，不能直接套用機制文件的 0–100 範例。
- 日常抽取使用整數 `Random.Range`，上限不含。酒館聊天 1–5、協助工作 23–27、宿舍聊天 28–32、喝酒 50–54。宿舍調情現為 `Random.Range(33,37)`，只會抽到 33–36。若資料含第 37 號，先確認是否應納入。
- 例：新增一段宿舍聊天時，先查 28–32 是否已滿。33 已由其他行動使用，直接擴大範圍會抽錯內容。先確認編號配置，再同步來源資料、選取邏輯及語系。

### 外出分流（main）

`Interactive_Outing` 設定 `isAlon = true`，`Interactive_TwoPersonOuting` 設為 false。兩者都進入 `ReadyOuting`。下表是選定地點時寫入的 `DramaNumber`，不等於章節序號。

| 地點 | 單獨外出 | 兩人同行 | 方法 |
| --- | --- | --- | --- |
| 海灘 | 3，累加 `party` | 4 | `GotoBeach` |
| 山丘 | 2，累加 `alonOuting` | 5 | `GotoHills` |
| 公園 | 2，累加 `alonOuting` | 6 | `GotoParks` |
| 商店街 | 2，累加 `alonOuting` | 7 | `GotoStreets` |

同行入口呼叫 `SetNumerica(5,0,0)`。選定後會存檔並轉入 `DramaScene`。單人三區共用 2，若企劃要求分區獨立推進，需先確認下游如何辨識地點與進度。測試取消及連點，避免偷扣時間或重複結算。

## 4. 劇情與日常資料不可混用

| 資料 | 入口與約定 |
| --- | --- |
| 劇情播放 | [GamePlayingManagerDrama.cs](LoveTide/Assets/Scripts/Drama/GamePlayingManagerDrama.cs) 讀取 `DramaNumber`，0 會先轉為 1，再選 `diaData`。核對場景內陣列和 [DialogData.cs](LoveTide/Assets/Scripts/DialogData.cs) 的 ScriptableObject。文件的 JSON 範例不能直接視為場景已掛載的資料。 |
| 養成對話 | [TextBoxTestPlaying.cs](LoveTide/Assets/Scripts/GamePlay/TextBoxTestPlaying.cs) 的 `TextDataLoad` 按 `EventIndex` 過濾，讀取 `DialogIndex`、`ActorName`、`Dailog` 等欄位。保留既有拼字。玩家名替換字串是 `playername`，企劃稿若用其他代稱，需在匯入時明確轉換。 |
| 動態文字 | 日常 ID 67 會覆寫前兩筆文字，匯入器若刪空列可能造成索引錯誤。先檢查資料列數再調整。 |

## 5. 交接與驗收

新增事件時，先填一行規格，未確認處標為「待定」。

> 周目／事件名 → 地點與同行狀態 → 日期、時段、前置旗標與道具 → 播放資料及編號 → 時間與數值變更 → 可否重複 → 存檔與返回點

- 企劃與編劇：分開記錄玩家、金毛、由香各自知道的資訊。可重複事件避免假定前一段隨機對話必定發生。把演出備註與可顯示台詞分開。
- 程式：保留既有序列化欄位、事件 ID、PlayerPrefs 鍵與 Unity 資產 GUID。若任務需要改動，列出受影響資產、資料轉換及舊存檔處理方式。
- 測試：至少覆蓋可觸發、條件不足、取消或連點、重進場景、存讀檔。涉及時段或好感時加測門檻前後各一值。涉及跨槽資料時用兩個測試槽。
- 回報：寫清分支、改了什麼、驗證方法、實際結果、未驗證項目。只讀過文件或程式時，明列尚未執行的遊戲流程。
