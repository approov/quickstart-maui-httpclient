using Foundation;

namespace ShapesApp;

// iOS 27 stops apps that do not use the scene life cycle. MAUI's scene delegate runs the app's window;
// Info.plist names it in UIApplicationSceneManifest.
[Register("SceneDelegate")]
public class SceneDelegate : MauiUISceneDelegate
{
}
