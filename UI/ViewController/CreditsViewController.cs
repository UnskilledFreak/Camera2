using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.ViewControllers;
using IPA.Utilities.Async;
using JetBrains.Annotations;
using Zenject;

namespace Camera2.UI.ViewController
{
    [ViewDefinition("Camera2.UI.Views.SideInfo.bsml")]
    [HotReload(RelativePathToLayout = "../Views/SideInfo.bsml")]
    internal class CreditsViewController : BSMLAutomaticViewController
    {
        internal static CreditsViewController Instance { get; private set; }

        internal static string SideInfo
        {
            get;
            set
            {
                field = value;
                UnityMainThreadTaskScheduler.Factory.StartNew(() => Instance?.NotifyPropertyChanged(nameof(_sideInfo)));
            }
        } = "Loading...";
        
        [Inject]
        public void Construct()
        {
            Instance = this;
        }

        [UsedImplicitly]
        // ReSharper disable once InconsistentNaming
        private string _title => "Credits";
        
        [UsedImplicitly] 
        // ReSharper disable once InconsistentNaming
        private string _sideInfo => SideInfo;
    }
}