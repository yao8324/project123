using static ArcaneArchive.Core.RiftText;
using ArcaneArchive.Knowledge;
using ArcaneArchive.UI;
using UnityEngine;
namespace ArcaneArchive.Interaction
{
    [DisallowMultipleComponent]
    public sealed class DemoBookTarget : MonoBehaviour, IInteractable
    {
        [SerializeField] private DemoBookRecord record;
        public DemoBookRecord Record => record;
        public string InteractionPrompt
        {
            get
            {
                if(!record)return "";
                var bindings=FindFirstObjectByType<ArcaneArchive.Core.LibraryInputBindings>();
                var key=bindings?bindings.Display("Interact"):ArcaneArchive.Core.TrackedView.Active?
                    ArcaneArchive.Core.LibraryLanguage.L("右扳机","Right trigger"):"E";
                return T(record.title)+"\n["+key+"] "+(record.opensTrial?T("查看封印试炼"):T("查看书籍介绍"));
            }
        }
        public void Interact(PlayerInteractor interactor)
        {
            if (record) FindFirstObjectByType<RecoveryMenu>()?.ShowBook(record);
        }
    }
}
