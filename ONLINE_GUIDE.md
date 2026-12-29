# Ad-Matai — מטווח אונליין | מדריך קצר

גרסה עצמאית ל־2–4 שחקנים, על הבראנץ `codex/shooting-range-online`. משתמשים ב־Unity **6000.3.25f1** וב־Photon Fusion **2.1.4**.

## 1. להוריד ולהפעיל

אם הריפו כבר אצלך: שמור שינויים מקומיים בקומיט וסגור את Unity לפני החלפת הבראנץ. מתוך תיקיית הפרויקט הרץ:

```powershell
git fetch origin
git switch codex/shooting-range-online
git lfs pull
```

אם כבר פתחת את הבראנץ בעבר, הרץ גם `git pull --ff-only` כדי לקבל עדכונים. אם אין לך עדיין עותק, אפשר להוריד ישר לתיקייה נפרדת:

```powershell
git clone --branch codex/shooting-range-online --single-branch https://github.com/CS-Ariel-GameDev-Project/Ad-Matai.git Ad-Matai-Online
```

פתח ב־Unity Hub עם הגרסה שצוינה, המתן לסיום הייבוא ופתח:

`Assets/OnlineShootingRange/Scenes/OnlineShootingRangeLobby.unity`

לחץ **Play**, הקלד שם של 2–16 תווים וצור חדר או הצטרף בקוד. **Fusion והגדרותיו כבר בריפו; אין צורך בייבוא נוסף או בחשבון Dashboard.** אם תמונות לא נטענות, ודא ש־Git LFS מותקן והרץ `git lfs pull`.
<img width="1433" height="726" alt="image" src="https://github.com/user-attachments/assets/1a87efde-1c58-4714-8b61-cc8d9e6e1236" />

## 2. איך משחקים

- אחד יוצר חדר ומשתף את הקוד בן ששת התווים; האחרים מצטרפים עם אותו קוד.
- רק מוביל החדר מתחיל, ורק כשיש לפחות שני שחקנים. לאחר ספירה של שלוש שניות מתחיל סיבוב של **30 שניות**.
- כולם מתחרים על **אותן מטרות**, אבל לכל שחקן ניקוד משלו. הפגיעה הראשונה שמאושרת במטרה מזכה רק את היורה שלה, והמטרה נעלמת אצל כולם.
- **אדומה: ‎+10 נקודות. ירוקה: ‎−10 נקודות.** ירוקה אינה מורידה זמן בגרסה הזאת. אפשר לרדת מתחת לאפס; החטאה אינה משנה ניקוד.
- המטרות מפוזרות באקראי. ניקוי כל האדומות מעלים גם את הירוקות ללא עונש; גלים מתחלפים גם לפי זמן.
- לכל משתתף חייל קבוע מתוך ארבעה עיצובים, עם השם והניקוד מתחתיו. ירייה מפעילה רק את החייל של היורה.
- בסיום, בעל הניקוד הגבוה ביותר מנצח; ניקוד שווה במקום הראשון הוא תיקו. מוצגות תוצאות בגרף, ומוביל החדר יכול להחזיר את כולם לחדר לסיבוב נוסף.

אם מישהו יוצא ונשארים לפחות שניים, הסיבוב ממשיך. אם המוביל יצא, ההובלה עוברת אוטומטית. החייל שיצא מוצג מעומעם וניקודו נשאר בתוצאות, אך הוא אינו מועמד לניצחון. אם נשאר רק שחקן אחד במהלך הסיבוב, הוא מופסק ללא מנצח; חוזרים לחדר ומצרפים עוד משתתפים. החדר סגור למצטרפים חדשים מהספירה לאחור ועד החזרה לחדר.
<img width="1433" height="742" alt="image" src="https://github.com/user-attachments/assets/f98ec2d1-e560-4770-a6ac-e71694d7251d" />

## 3. איפה הקוד ומה כל רכיב עושה

כל הנתיבים בטבלה יחסיים לתיקייה **`Assets/OnlineShootingRange/Scripts/`**.

| קובץ | אחריות |
| --- | --- |
| [Rooms/OnlineRoomConnection.cs](Assets/OnlineShootingRange/Scripts/Rooms/OnlineRoomConnection.cs) | חיבור ל־Photon, יצירה והצטרפות בקוד, יציאה ושגיאות. |
| [Rooms/OnlineRoomPlayer.cs](Assets/OnlineShootingRange/Scripts/Rooms/OnlineRoomPlayer.cs) | אובייקט רשת לכל משתתף, מסנכרן את השם. |
| [Rooms/OnlineRoomRoster.cs](Assets/OnlineShootingRange/Scripts/Rooms/OnlineRoomRoster.cs) | מחזיק את רשימת המשתתפים ואת ההפניה לסיבוב המשותף. |
| [Gameplay/OnlineRangeRound.cs](Assets/OnlineShootingRange/Scripts/Gameplay/OnlineRangeRound.cs) | שעון, משתתפים וניקוד; מאמת בקשות התחלה וירי ומטפל בסיום ובניתוקים. |
| [Gameplay/OnlineRangeWaveSpawner.cs](Assets/OnlineShootingRange/Scripts/Gameplay/OnlineRangeWaveSpawner.cs) | הגרלת מטרות עם מרווחים, סנכרון הגל ומניעת פגיעה כפולה. |
| [UI/OnlineRoomView.cs](Assets/OnlineShootingRange/Scripts/UI/OnlineRoomView.cs) | מסך הכניסה וההמתנה: שדות, כפתורים, קוד החדר ורשימת משתתפים. |
| [UI/OnlineRangeView.cs](Assets/OnlineShootingRange/Scripts/UI/OnlineRangeView.cs) | מחבר את מצב הסיבוב לתצוגה, לשעון, לניקוד המקומי, לירי ולסאונד. |
| [UI/OnlineRangeTargetView.cs](Assets/OnlineShootingRange/Scripts/UI/OnlineRangeTargetView.cs) | תצוגת מטרה ושבירה; מעביר לחיצה לבקשת ירי ובודק את אזור הלחיצה. |
| [UI/OnlineRangeInputArea.cs](Assets/OnlineShootingRange/Scripts/UI/OnlineRangeInputArea.cs) | לחיצה על שטח ריק: מציגה ירייה ללא שינוי בניקוד. |
| [UI/OnlineRangeShooterView.cs](Assets/OnlineShootingRange/Scripts/UI/OnlineRangeShooterView.cs) | החייל של משתתף אחד: שם, ניקוד, הבזק ירי ופידבק לשינוי בניקוד. |
| [UI/OnlineRangeResultsView.cs](Assets/OnlineShootingRange/Scripts/UI/OnlineRangeResultsView.cs) | ממיין את התוצאות ומציג מנצח או תיקו ועמודות לניקוד חיובי ושלילי. |

**החלוקה ברשת:** ב־Shared Mode, מוביל החדר מכריע בפגיעות ומנהל את הסיבוב. האחרים שולחים בקשות ירי; המצב והניקוד מסתנכרנים לכולם, והתצוגה מתעדכנת בהתאם.

## 4. אסטים, הגדרות וטוויקינג

- **טוויקינג:** פתח `Assets/OnlineShootingRange/Prefabs/OnlineRangeRound.prefab`. ברכיב `OnlineRangeRound` משנים זמן וניקוד; ב־`OnlineRangeWaveSpawner` משנים כמות מטרות, ירוקות, תזמון ומרווחים. כרגע: **8–12 מטרות**, זמן גל **2.6 שניות**, והשהיה **0.2 שניות**.
- **משתתף ברשת:** `Assets/OnlineShootingRange/Prefabs/OnlineRoomPlayer.prefab`.
- **ארבעת החיילים:** `Assets/OnlineShootingRange/Art/OnlineSoldiers.png`, חתוך לשמונה ספרייטים — עמידת ירי והבזק לכל חייל.
- **SDK והגדרות Photon:** `Assets/Photon/`. ה־App ID נמצא ב־`Assets/Photon/Fusion/Resources/PhotonAppSettings.asset`: `db6a9e1f-276d-4163-ad0e-41bdf4009623`.
- **כדי להיפגש באותו חדר:** להשאיר את אותו App ID, אזור `eu` ו־App Version בשם `shooting-range-online-v1`. שני האחרונים מוגדרים ברכיב `OnlineRoomConnection` בסצנה.

זו גרסה עצמאית, ללא חיבור למפה, ל־XP או לשמירה של המשחק המקורי. כלי הבנייה והבדיקה הזמניים בתיקיית `Temp` אינם נדרשים להרצה ואינם חלק מהבראנץ שנדחף.

## 5. הבדיקה המשותפת

אחרי ההעלאה ל־itch.io, ניכנס **משני מחשבים לאותו קישור** ונצטרף באותו קוד. נבדוק פגיעות משותפות, ירוקה, סיום, סיבוב נוסף וניתוקים.

כבר נבדקו ארבעה חיבורי Photon במקביל מהעורך. בדיקת הבילד בדפדפנים נפרדים עדיין נדרשת. אם בונים מקומית, בפרופיל ה־Web הנפרד צריכה להיות מסומנת רק הסצנה `OnlineShootingRangeLobby` באינדקס 0.
<img width="1435" height="733" alt="image" src="https://github.com/user-attachments/assets/e7867d07-f1d1-4f04-a97f-ca7ba81db054" />
