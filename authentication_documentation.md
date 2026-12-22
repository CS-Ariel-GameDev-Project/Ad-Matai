<div dir="rtl">

# תיעוד מערכת הרשמה וכניסה ושמירה בענן – עד מתי?! (Ad-Matai)

## 1. סקירה כללית

המשחק **"עד מתי?!"** כולל מערכת התחברות והרשמה המאפשרת לכל שחקן להיכנס עם שם משתמש אישי באנגלית, כדי לעקוב אחר הביצועים וההתקדמות שלו מול שירותי הענן של יוניטי (<span dir="ltr">`Unity Authentication`</span> ו־<span dir="ltr">`Unity Cloud Save`</span>).

העיצוב ומבנה המסך ממוקמים בסצנה:

<div dir="ltr" align="left">

`Assets/Scenes/Opening.unity`

</div>

## 2. ארכיטקטורה וקבצי קוד עיקריים

הקוד של מערכת ההתחברות וההרשמה נמצא בתיקייה <span dir="ltr">`Assets/Scripts/Opening`</span> ומחולק לשני סקריפטים עיקריים:

1. **<span dir="ltr">`OpeningLoginController.cs`</span>** – אחראי על ממשק המשתמש והלוגיקה של הטופס:
   * <span dir="ltr">`ShowSignIn()`</span> – הצגת מסך ההתחברות למשתמשים קיימים.
   * <span dir="ltr">`ShowRegistration()`</span> – הצגת מסך ההרשמה למשתמשים חדשים.
   * <span dir="ltr">`Submit()`</span> – טיפול בשליחת הטופס ובאימות הקלט.
   * ניהול שדות הקלט, הכפתורים והצגת הודעות השגיאה וההכוונה לשחקן.

2. **<span dir="ltr">`OpeningAccountService.cs`</span>** – אחראי על התקשורת בפועל מול <span dir="ltr">`Unity Authentication`</span>:
   * <span dir="ltr">`SignUpWithUsernamePasswordAsync`</span> – רישום משתמש חדש במערכת.
   * <span dir="ltr">`SignInWithUsernamePasswordAsync`</span> – התחברות משתמש קיים למערכת.

## 3. זרימת המשתמש וצילומי מסך

### שלב א': מסך התחברות

בכניסה למשחק מוצג מסך הפתיחה של **"עד מתי?!"** עם חלון התחברות שבו השחקן מתבקש להזין שם משתמש באנגלית (**הזינו שם משתמש באנגלית**) וללחוץ על כפתור **התחבר**.

<img width="1312" height="771" alt="image" src="https://github.com/user-attachments/assets/4e473755-5f43-47b9-ba72-b2b27f0525c1" />

### שלב ב': מסך הרשמה

במידה ושם המשתמש שהוזן אינו קיים במערכת, השחקן מועבר אוטומטית למסך **הרשמה** עם הודעה ברורה: *"המשתמש לא קיים. אפשר להירשם כאן"*.
כאן השחקן יכול ללחוץ על **הירשם** כדי ליצור משתמש חדש (למשל <span dir="ltr">`elon`</span>), או על **חזרה** כדי לחזור למסך ההתחברות.

<img width="1215" height="731" alt="image" src="https://github.com/user-attachments/assets/415c9f90-e745-49f7-92ca-e300fa52d112" />


## 4. שמירת נתוני השחקן בענן (Unity Cloud Save)

לאחר ההתחברות, התקדמות השחקן נשמרת אוטומטית בענן של יוניטי תחת הפרופיל האישי שלו. הנתונים הנשמרים כוללים:

| שדה (<span dir="ltr">Key</span>) | דוגמה לערך | תיאור |
| :--- | :--- | :--- |
| <span dir="ltr">`rank`</span> | `"סמל"` | דרגתו הנוכחית של השחקן במשחק. |
| <span dir="ltr">`tutorials_completed`</span> | `"..., מטבח, ש"ג, רחבת מסדרים"` | רשימת המיני-משחקים / התחנות שהשחקן השלים בהצלחה. |
| <span dir="ltr">`username`</span> | `"yovel"` | שם המשתמש הייחודי באנגלית שאיתו השחקן התחבר. |
| <span dir="ltr">`xp`</span> | <span dir="ltr">`100`</span> | כמות נקודות הניסיון (XP) שצבר השחקן. |

<img width="781" height="273" alt="image" src="https://github.com/user-attachments/assets/daf4c8f5-3081-4e0b-85fd-7c82c71f7f89" />
