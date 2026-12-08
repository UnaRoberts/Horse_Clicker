/// A scene has the sprites, the objects
/// A scene is a collection of sprites and objects that make up a specific part of the game.
/// It can represent different levels, menus, or any other distinct area within the game.
/// Each scene can have its own unique set of sprites, background, and logic.

namespace HorseClicker
{
    public abstract class Scene
    {
        private readonly List<GameComponent> _components = [];

        public bool Entered; // set by the SceneManager the first time we visit
        public SceneId? RequestedScene; // set this to ask the SceneManager to switch scenes

        public void Add(GameComponent c) => _components.Add(c);
        public void Remove(GameComponent c) => _components.Remove(c);
        public void ClearComponents() => _components.Clear();

        // Where pop-up messages are centred (the pen scene centres them over the pen)
        public virtual int ToastCenterX => Raylib_cs.Raylib.GetScreenWidth() / 2 + Sidebar.Width / 2;

        public virtual void OnEnter() { }
        public virtual void OnExit() { }

        public virtual void Update(float deltaTime)
        {
            foreach (GameComponent c in _components.ToList())
                if (c.Enabled) c.Update(deltaTime);
        }

        public virtual void Draw()
        {
            foreach (DrawableGameComponent c in _components.OfType<DrawableGameComponent>().ToList())
                if (c.Visible) c.Draw();
        }
    }
}
