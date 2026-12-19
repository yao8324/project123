using UnityEngine;
using UnityEngine.EventSystems;
using ArcaneArchive.Core;

namespace ArcaneArchive.UI
{
    internal sealed class CoverHover : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
    {
        RectTransform rule;
        float shown;
        bool over;
        internal void Bind(RectTransform line){rule=line;line.localScale=Vector3.zero;}
        public void OnPointerEnter(PointerEventData e)
        {
            over=true;
            var source=transform.parent.GetComponent<AudioSource>();
            if(!source)
            {
                source=transform.parent.gameObject.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.clip=Resources.Load<AudioClip>("WorldMerge/Audio/sfx_pageflip");
                source.volume=.12f;
            }
            if(source.clip && !source.isPlaying)source.Play();
        }
        public void OnPointerExit(PointerEventData e)=>over=false;
        void Update()
        {
            if(!rule)return;
            shown=Mathf.MoveTowards(shown,over?1:0,WorldMergeSettings.ReducedMotion?1:Time.unscaledDeltaTime*6);
            rule.localScale=new Vector3(shown,1,1);
        }
    }
}
