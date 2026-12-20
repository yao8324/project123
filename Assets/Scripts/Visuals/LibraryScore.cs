using UnityEngine;
using UnityEngine.SceneManagement;
using ArcaneArchive.Core;
using ArcaneArchive.Player;
using ArcaneArchive.Soulbinder;
using ArcaneArchive.UI;

namespace ArcaneArchive.Visuals
{
    // One conductor spans the route. Sources with a zero target fade to a stop.
    internal sealed class LibraryScore : MonoBehaviour
    {
        const string Folder="WorldMerge/Score/";
        static LibraryScore instance;
        readonly AudioSource[] music=new AudioSource[2];
        readonly AudioClip[] steps=new AudioClip[3];
        AudioSource room,foley;
        FirstPersonController walker;
        BookCampaign campaign;
        BossEncounter boss;
        SoulbinderLevel soul;
        MemoryLibraryScreen library;
        int channel,step;
        float stride;
        string scene,track;
        AudioClip page;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if(instance)return;
            instance=new GameObject("Sixth Chime · Score").AddComponent<LibraryScore>();
            DontDestroyOnLoad(instance.gameObject);
            instance.Setup();
        }

        AudioSource Source(bool repeat)
        {
            var s=gameObject.AddComponent<AudioSource>();
            s.loop=repeat;s.playOnAwake=false;s.spatialBlend=0;s.volume=0;
            return s;
        }

        void Setup()
        {
            music[0]=Source(true);music[1]=Source(true);
            room=Source(true);room.clip=Resources.Load<AudioClip>(Folder+"room");
            foley=Source(false);foley.volume=1;
            page=Resources.Load<AudioClip>("WorldMerge/Audio/sfx_pageflip");
            for(int i=0;i<steps.Length;i++)steps[i]=Resources.Load<AudioClip>(Folder+"step"+i);
            SceneManager.sceneLoaded+=Bind;
            Bind(SceneManager.GetActiveScene(),LoadSceneMode.Single);
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded-=Bind;
            if(instance==this)instance=null;
        }

        void Bind(Scene loaded,LoadSceneMode mode)
        {
            if(mode==LoadSceneMode.Additive)
            {
                if(loaded.name=="SoulbinderComplete")
                    foreach(var root in loaded.GetRootGameObjects())
                    {
                        var level=root.GetComponentInChildren<SoulbinderLevel>(true);
                        if(level){soul=level;break;}
                    }
                return;
            }
            scene=loaded.name;
            walker=FindFirstObjectByType<FirstPersonController>();
            library=FindFirstObjectByType<MemoryLibraryScreen>();
            campaign=FindFirstObjectByType<BookCampaign>();
            soul=FindFirstObjectByType<SoulbinderLevel>();
            boss=FindFirstObjectByType<BossEncounter>();
            stride=0;
        }

        internal static void TurnPage()
        {
            if(instance && instance.page)instance.foley.PlayOneShot(instance.page,.24f);
        }

        float StepVolume(bool sprinting)
        {
            float volume=sprinting?.37f:.21f;
            return scene==MemoryLibraryFlow.Visitor ? volume*.35f : volume;
        }

        static void Fade(AudioSource source,float target,float rate)
        {
            if(target>0 && source.clip && !source.isPlaying)source.Play();
            source.volume=Mathf.MoveTowards(source.volume,target,rate*Time.unscaledDeltaTime);
            if(source.volume<=0 && target<=0 && source.isPlaying)source.Stop();
        }

        void Mix(string id,float level,float air)
        {
            if(id!=null && id!=track)
            {
                channel=1-channel;
                var next=music[channel];
                next.Stop();
                next.clip=Resources.Load<AudioClip>(Folder+id);
                next.volume=0;
                track=id;
                if(LibraryDataPaths.IsTest)Debug.Log("[Chime score] "+scene+" / "+id+" length="+(next.clip?next.clip.length:0));
            }
            Fade(music[1-channel],0,.64f);
            Fade(music[channel],level,level==0?1.9f:.37f);
            Fade(room,air,.4f);
        }

        void Update()
        {
            // Paused loops report isPlaying == false. Let the seal resume them at the saved sample.
            if(CoreSealSequence.PlayingBells)return;
            var film=WorldMergeDirector.Active;
            if(film)
            {
                if(film.Dawn)Mix("dawn",.24f,0);
                else if(film.SignalLost)Mix(null,0,0);
                else Mix(film.Reformed?"stacks":"paper",.112f,0);
                return;
            }
            if(library && library.LetterPlaying){Mix(null,0,0);return;}
            if(scene==MemoryLibraryFlow.Menu){Mix("cover",.34f,.068f);return;}
            if(!soul && (scene=="SoulbinderComplete" || SoulbinderCampaignBridge.Active))soul=FindFirstObjectByType<SoulbinderLevel>();
            if(!campaign && scene==MemoryLibraryFlow.Riftwatch)campaign=FindFirstObjectByType<BookCampaign>();
            if(!boss && campaign)boss=campaign.GetComponent<BossEncounter>();
            bool moving=true;
            if(soul && soul.Started && soul.Model.Phase!=EncounterPhase.Won && soul.Model.Phase!=EncounterPhase.Lost)
                Mix("chains",soul.IsPaused?.13f:.36f,0);
            else if((soul && soul.DefeatPlaying)||(boss && boss.DefeatPlaying))
                Mix(null,0,0);
            else if(boss && boss.IsActive && !boss.IsFinished)
                Mix(boss.KnightMode?"oath":"watch",boss.IsPaused?.14f:boss.Phase>1?.42f:.36f,0);
            else if(library && scene==MemoryLibraryFlow.Visitor)
            {
                bool quiet=library.QuietReading || library.VisitingMenu;
                Mix("dawn",quiet?.135f:.29f,quiet?.045f:.09f);
                moving=!quiet;
            }
            else if(scene==MemoryLibraryFlow.Bedroom)Mix("paper",.23f,.098f);
            else if(campaign && (campaign.ShowingStory || campaign.CinematicPlaying))
                Mix("paper",.20f,.02f);
            else if(scene==MemoryLibraryFlow.Riftwatch || soul)Mix("stacks",.27f,.065f);
            else if(scene=="MilanLibrary_Magic_V6" || scene=="LibraryMain")Mix("dawn",.25f,.085f);
            else Mix(null,0,0);
            var feet=soul?soul.player:walker;
            if(moving && feet && feet.isActiveAndEnabled && feet.GameplayInputEnabled && feet.IsGrounded && feet.IsMoving && !feet.SimulationPaused)
            {
                stride+=Mathf.Min(feet.PlanarSpeed,6)*Time.deltaTime;
                if(stride>1.57f)
                {
                    stride=0;
                    var clip=steps[step++%steps.Length];
                    if(clip)foley.PlayOneShot(clip,StepVolume(feet.IsSprinting));
                }
            }
            else stride=0;
        }
    }
}
