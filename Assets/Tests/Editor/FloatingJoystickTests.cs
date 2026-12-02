using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class FloatingJoystickTests
{
    [UnityTest]
    public IEnumerator StickUsesTouchOriginAndKeepsOneOwner()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
        yield return null;
        StartGameFixture.ClickStart();
        yield return null;
        Canvas.ForceUpdateCanvases();
        var stick = Object.FindFirstObjectByType<FloatingJoystick>();
        var reader = Object.FindFirstObjectByType<PlayerInputReader>();
        var run = Object.FindFirstObjectByType<GameManager>();
        var region = (RectTransform)stick.transform;
        var plate = (RectTransform)region.Find("Joystick Background");
        Vector2 ScreenPoint(Vector2 p) => RectTransformUtility.WorldToScreenPoint(null, region.TransformPoint(p));
        var finger = new PointerEventData(EventSystem.current) { pointerId = 1, position = ScreenPoint(Vector2.zero) };
        Assert.IsFalse(stick.IsRaycastLocationValid(ScreenPoint(region.rect.min + Vector2.one), null));
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(finger, hits);
        Assert.IsNotEmpty(hits, $"Touch surface at {finger.position}, region {region.rect}, screen {Screen.width}x{Screen.height}, valid {stick.IsRaycastLocationValid(finger.position, null)}, culled {region.GetComponent<CanvasRenderer>().cull}");
        Assert.AreSame(stick.gameObject, hits[0].gameObject);
        stick.OnPointerDown(finger);
        Assert.IsTrue(plate.gameObject.activeSelf);
        Assert.AreEqual(Vector2.zero, reader.Movement);
        finger.position = ScreenPoint(Vector2.right * 35f);
        stick.OnDrag(finger);
        yield return null;
        yield return null;
        Assert.That(reader.Movement.x, Is.InRange(.2f, .8f), $"Handle {plate.GetChild(0).localPosition}, virtual stick {(stick.control as UnityEngine.InputSystem.Controls.StickControl)?.ReadValue()}");
        var second = new PointerEventData(EventSystem.current) { pointerId = 2, position = finger.position };
        stick.OnPointerDown(second);
        stick.OnPointerUp(second);
        Assert.IsTrue(plate.gameObject.activeSelf);
        finger.position = ScreenPoint(region.rect.max + Vector2.one * 300f);
        stick.OnDrag(finger);
        yield return null;
        yield return null;
        Assert.AreEqual(1f, reader.Movement.magnitude, .001f);
        stick.OnPointerUp(finger);
        yield return null;
        yield return null;
        Assert.AreEqual(Vector2.zero, reader.Movement);
        Assert.IsFalse(plate.gameObject.activeSelf);
        finger.position = ScreenPoint(Vector2.right * 16f);
        stick.OnPointerDown(finger);
        Assert.AreEqual(16, plate.localPosition.x, .01);
        finger.position = ScreenPoint(Vector2.left * 100f);
        stick.OnDrag(finger);
        yield return null;
        yield return null;
        run.Pause();
        yield return null;
        yield return null;
        Assert.AreEqual(Vector2.zero, reader.Movement);
        run.Resume();
        Assert.IsFalse(plate.gameObject.activeSelf);
        finger.position = ScreenPoint(Vector2.zero);
        stick.OnPointerDown(finger);
        finger.position = ScreenPoint(Vector2.up * 70);
        stick.OnDrag(finger);
        yield return null;
        yield return null;
        stick.SendMessage("OnApplicationFocus", false);
        yield return null;
        yield return null;
        Assert.AreEqual(Vector2.zero, reader.Movement);
        Assert.IsFalse(plate.gameObject.activeSelf);
        stick.OnDrag(finger);
        Assert.IsFalse(plate.gameObject.activeSelf);
        yield return new ExitPlayMode();
    }
}
