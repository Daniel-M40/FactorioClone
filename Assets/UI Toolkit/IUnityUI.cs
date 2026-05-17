using UI.Enums;

namespace UI
{
    public interface IUnityUI
    {
        //Event fired when we exit from the UI
        public event System.Action<EGameUIState> OnExit;
        
        public void ExitBtnClicked();
        
        public void Show();

        public void Hide();
    }
}