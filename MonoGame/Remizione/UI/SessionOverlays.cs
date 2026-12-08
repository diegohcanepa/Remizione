using Engendro;
using Engendro.Audio;

namespace Remizione
{
    /// <summary>
    /// SessionOverlays
    /// </summary>
    public sealed class SessionOverlays
    {
        #region Private fields

        private readonly EchoScene echoScene;
        private readonly InventoryScene inventoryScene;
        private readonly ItemInfoScene itemInfoScene;
        private readonly MiniMapScene miniMapScene;
        private readonly NarrationScene narrationScene;
        private readonly GameSession session;

        #endregion

        #region Constructor

        // Constructor
        public SessionOverlays(GameSession session)
        {
            this.session = session;
            this.echoScene = new(session);
            this.narrationScene = new(session);
            this.inventoryScene = new(session);
            this.miniMapScene = new(session);
            this.itemInfoScene = new(session);
        }

        #endregion

        #region Private members

        // PushScene
        private void PushScene<T>(Scene scene) where T : Scene
        {
            if (session.Game.SceneManager.CurrentScene is not T)
                session.Game.SceneManager.Push(scene);
        }

        // StopPlayer
        private void StopPlayer()
        {
            session.Player?.StopMoving();
            session.Camera.FocusTarget();
        }

        #endregion

        // ShowDialog
        public void ShowDialog(Dialog dialog)
        {
            session.DialogOptionId = -1;
            var scene = new DialogScene(session, dialog);
            session.Game.SceneManager.Push(scene);
        }

        // ShowEcho
        public void ShowEcho(string displayText)
        {
            PushScene<EchoScene>(echoScene);
            echoScene.Show(displayText);
        }

        // ShowInfo
        public void ShowInfo(string text)
        {
            if (session.Game.SceneManager.CurrentScene is not InfoScene)
            {
                session.Game.SceneManager.PopUntil(session);
                var scene = new InfoScene();
                session.Game.SceneManager.Push(scene);
                scene.Show(text);
            }
        }

        // ShowInventory
        public void ShowInventory()
        {
            session.Game.SceneManager.Push(inventoryScene);
        }

        // ShowItemInfo
        public void ShowItemInfo(Item item)
        {
            itemInfoScene.Show(item);
            PushScene<ItemInfoScene>(itemInfoScene);
        }

        // ShowMiniMap
        public void ShowMiniMap()
        {
            PushScene<MiniMapScene>(miniMapScene);
        }

        // ShowNarration
        public void ShowNarration(string text, string soundName)
        {
            PushScene<NarrationScene>(narrationScene);
            narrationScene.Show(text, soundName);
        }
    }
}