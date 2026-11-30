using System.Collections;
using NUnit.Framework;
using UnityEngine;

public class CameraAndFadeTests : IsolatedGameTests
{
    private Camera camera;

    [SetUp]
    public void CreateCamera()
    {
        camera = GameTestTools.Object("Camera").AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5;
        camera.aspect = 2;
    }

    [TestCase(3, 2, 3, 2)]
    [TestCase(100, 100, 10, 10)]
    [TestCase(-100, -100, -10, -10)]
    public void Follow_ClampsCameraInsideMap(float x, float y, float expectedX, float expectedY)
    {
        var follow = camera.gameObject.AddComponent<CameraFollow>();
        var target = GameTestTools.Object("Target").transform;
        target.position = new Vector3(x, y, 0);
        GameTestTools.Set(follow, "target", target);
        GameTestTools.Set(follow, "mapSize", new Vector2(40, 30));
        GameTestTools.Call(follow, "Start");
        GameTestTools.Call(follow, "LateUpdate");
        Assert.That(camera.transform.position, Is.EqualTo(new Vector3(expectedX, expectedY, -10)));
    }

    [Test]
    public void Follow_ViewBiggerThanMapStaysCentered()
    {
        var follow = camera.gameObject.AddComponent<CameraFollow>();
        var target = GameTestTools.Object("Target").transform;
        target.position = new Vector3(20, 20);
        GameTestTools.Set(follow, "target", target);
        GameTestTools.Set(follow, "mapSize", new Vector2(4, 4));
        GameTestTools.Call(follow, "Start");
        GameTestTools.Call(follow, "LateUpdate");
        Assert.That(camera.transform.position, Is.EqualTo(new Vector3(0, 0, -10)));
    }

    [Test]
    public void Follow_NoTargetLeavesCameraWhereItWas()
    {
        var follow = camera.gameObject.AddComponent<CameraFollow>();
        camera.transform.position = new Vector3(1, 2, -10);
        GameTestTools.Call(follow, "LateUpdate");
        Assert.That(camera.transform.position, Is.EqualTo(new Vector3(1, 2, -10)));
    }

    [Test]
    public void Orientation_UsesShortSideOfCurrentGameView()
    {
        Assert.That(Mathf.Min(Screen.width, Screen.height), Is.GreaterThan(0));
        var sizing = camera.gameObject.AddComponent<CameraOrientationSize>();
        GameTestTools.Set(sizing, "landscapeSize", 5f);
        GameTestTools.Call(sizing, "Awake");
        GameTestTools.Call(sizing, "Update");
        float expected = 5f * Screen.height / Mathf.Min(Screen.width, Screen.height);
        Assert.That(camera.orthographicSize, Is.EqualTo(expected).Within(0.001f));
    }

    [Test]
    public void Minimap_IsTopRightWithFourToThreePixelAspect()
    {
        var layout = camera.gameObject.AddComponent<MinimapLayout>();
        GameTestTools.Call(layout, "Awake");
        GameTestTools.Call(layout, "Update");
        Rect rect = camera.rect;
        float width = rect.width * Screen.width;
        float height = rect.height * Screen.height;
        float margin = Mathf.Min(Screen.width, Screen.height) * 0.02f;
        Assert.That(width / height, Is.EqualTo(4f / 3f).Within(0.001f));
        Assert.That((1 - rect.xMax) * Screen.width, Is.EqualTo(margin).Within(0.01f));
        Assert.That((1 - rect.yMax) * Screen.height, Is.EqualTo(margin).Within(0.01f));
        Assert.That(rect.xMin, Is.GreaterThanOrEqualTo(0));
        Assert.That(rect.yMin, Is.GreaterThanOrEqualTo(0));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Backdrop_CoversBothAxesWithoutStretching(bool center)
    {
        var texture = new Texture2D(20, 10);
        var sprite = Sprite.Create(texture, new Rect(0, 0, 20, 10), Vector2.one * 0.5f, 10);
        try
        {
            var backdrop = GameTestTools.Object("Backdrop");
            backdrop.transform.position = new Vector3(4, 3, 7);
            backdrop.AddComponent<SpriteRenderer>().sprite = sprite;
            var fit = backdrop.AddComponent<FitBackgroundToCamera>();
            GameTestTools.Set(fit, "targetCamera", camera);
            GameTestTools.Set(fit, "centerOnCamera", center);
            camera.transform.position = new Vector3(1, 2, -10);
            GameTestTools.Call(fit, "LateUpdate");
            Assert.That(backdrop.transform.localScale.x, Is.EqualTo(10f).Within(0.001f));
            Assert.That(backdrop.transform.localScale.y, Is.EqualTo(10f).Within(0.001f));
            Assert.That(backdrop.transform.position, Is.EqualTo(center ? new Vector3(1, 2, 7) : new Vector3(4, 3, 7)));
        }
        finally { Object.DestroyImmediate(sprite); Object.DestroyImmediate(texture); }
    }

    [Test]
    public void Backdrop_MissingSpriteDoesNotChangeScale()
    {
        var fit = GameTestTools.Object("Backdrop").AddComponent<FitBackgroundToCamera>();
        GameTestTools.Set(fit, "targetCamera", camera);
        fit.transform.localScale = new Vector3(2, 3, 1);
        GameTestTools.Call(fit, "LateUpdate");
        Assert.That(fit.transform.localScale, Is.EqualTo(new Vector3(2, 3, 1)));
    }

    [TestCase(true, 1f)]
    [TestCase(false, 0f)]
    public void Fade_AwakeStartsAtRequestedOpacity(bool fadeIn, float expected)
    {
        var overlay = GameTestTools.Object("Overlay").AddComponent<CanvasGroup>();
        var fade = overlay.gameObject.AddComponent<ScreenFade>();
        GameTestTools.Set(fade, "overlay", overlay);
        GameTestTools.Set(fade, "fadeInOnStart", fadeIn);
        GameTestTools.Call(fade, "Awake");
        Assert.That(overlay.alpha, Is.EqualTo(expected));
    }

    [Test]
    public void Fade_ZeroDurationFinishesAtExactBlackAndClear()
    {
        var overlay = GameTestTools.Object("Overlay").AddComponent<CanvasGroup>();
        var fade = overlay.gameObject.AddComponent<ScreenFade>();
        GameTestTools.Set(fade, "overlay", overlay);
        GameTestTools.Set(fade, "duration", 0f);
        GameTestTools.RunImmediate(fade.FadeToBlack());
        Assert.That(overlay.alpha, Is.EqualTo(1));
        GameTestTools.RunImmediate(fade.FadeFromBlack());
        Assert.That(overlay.alpha, Is.Zero);
    }
}
