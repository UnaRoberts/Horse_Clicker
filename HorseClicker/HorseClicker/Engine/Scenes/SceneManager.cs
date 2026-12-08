/// <summary>
/// The scene manager is responsible for managing the different scenes in the game.
/// It has a list of scenes and can switch between them as needed.
/// </summary>

namespace HorseClicker
{
    public enum SceneId { Pen, Race, Battle }

    public class SceneManager
    {
        private readonly Dictionary<SceneId, Scene> scenes = new(); // our list of scenes in the game

        public SceneId CurrentId { get; private set; }
        public Scene CurrentScene => scenes[CurrentId];

        public SceneManager()
        {
            AddScene(SceneId.Pen, new PenScene());
            AddScene(SceneId.Race, new RaceScene());
            AddScene(SceneId.Battle, new BattleScene());
        }

        public void AddScene(SceneId id, Scene scene)
        {
            scenes[id] = scene;
        }

        public void ChangeScene(SceneId id)
        {
            if (!scenes.ContainsKey(id)) return; // ignore scenes that aren't registered yet
            if (id == CurrentId && scenes[id].Entered) return;

            if (scenes.ContainsKey(CurrentId))
                CurrentScene.OnExit();

            CurrentId = id;
            FloatingText.Clear();
            CurrentScene.Entered = true;
            CurrentScene.OnEnter();
        }

        public void Update(float deltaTime)
        {
            CurrentScene.Update(deltaTime);

            // A scene can ask to go somewhere else (e.g. "Back home" button)
            if (CurrentScene.RequestedScene is SceneId next)
            {
                CurrentScene.RequestedScene = null;
                ChangeScene(next);
            }
        }

        public void Draw() => CurrentScene.Draw();
    }
}
