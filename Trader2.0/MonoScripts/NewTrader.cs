using System.Collections.Generic;
using UnityEngine;

public class NewTrader : MonoBehaviour, Hoverable, Interactable
{
    private static NewTrader? m_instance;
    public string m_name = "Knarr";

    public float m_standRange = 15f;

    public float m_greetRange = 5f;

    public float m_byeRange = 5f;

    [Header("Dialog")]
    public float m_hideDialogDelay = 5f;

    public float m_randomTalkInterval = 30f;

    public List<string> m_randomTalk = new List<string>();

    public List<string> m_randomGreets = new List<string>();

    public List<string> m_randomGoodbye = new List<string>();

    public List<string> m_randomStartTrade = new List<string>();

    public List<string> m_randomBuy = new List<string>();

    public List<string> m_randomSell = new List<string>();

    public EffectList m_randomTalkFX = new EffectList();

    public EffectList m_randomGreetFX = new EffectList();

    public EffectList m_randomGoodbyeFX = new EffectList();

    public EffectList m_randomStartTradeFX = new EffectList();

    public EffectList m_randomSellFX = new EffectList();

    public SnapToGround? _snapper;

    private bool m_didGreet = false;

    private bool m_didGoodbye = false;

    private Animator? m_animator;

    public static NewTrader? instance => m_instance;

    [SerializeField] internal OdinStore? _store;


    [SerializeField] internal float rotateAtPlayerSpeed;
    private static readonly int BlendHash = Animator.StringToHash("Blend");

    [SerializeField] private float nextTime { get; set; }

    [SerializeField] internal ZNetView? m_netview;

    private void Start()
    {
        m_animator = GetComponentInChildren<Animator>();
        InvokeRepeating(nameof(RandomTalk), m_randomTalkInterval, m_randomTalkInterval);
        _snapper = GetComponent<SnapToGround>();
        if(_snapper)_snapper.Snap();
    }

    private void Awake()
    {
        m_instance = this;
    }

    private void OnDestroy()
    {
        if (m_instance == this)
        {
            m_instance = null;
        }
    }


    // LateUpdate removed — Knarr.cs (asset bundle) handles animation, head rotation, and greet/goodbye.

    private void RandomTalk()
    {
        if(m_animator!.GetFloat(BlendHash) > 0.5f && !StoreGui.IsVisible() && Player.IsPlayerInRange(base.transform.position, m_greetRange))
        {
            Say(m_randomTalk, "Talk");
            if (Trader20.Trader20.KnarrPlaySound!.Value)
            {
                PlayRandomFX(m_randomTalkFX);
            }
        }
    }

    public string GetHoverText()
    {
        if (OdinStore.instance != null && OdinStore.instance.IsActive())
            return "";
        return Localization.instance.Localize(m_name + "\n[<color=yellow><b>$KEY_Use</b></color>] $raven_interact");
    }

    public string GetHoverName()
    {
        return Localization.instance.Localize(m_name);
    }

    public float GetHoverOffset() => 0f;

    public bool Interact(Humanoid character, bool hold, bool alt)
    {
        if (hold)
        {
            return false;
        }
        if (OdinStore.instance != null) OdinStore.instance.Show();
        Say(m_randomStartTrade, "Talk");
        if (Trader20.Trader20.KnarrPlaySound!.Value)
        {
            PlayRandomFX(m_randomStartTradeFX);
        }
        return true;
    }
	

    private void Say(List<string> texts, string trigger)
    {
        if (texts.Count == 0) return;
        Say(texts[UnityEngine.Random.Range(0, texts.Count)], trigger);
    }

    private void Say(string text, string trigger)
    {
        Chat.instance.SetNpcText(base.gameObject, Vector3.up * 1.5f, 20f, m_hideDialogDelay, "", text, large: false);
        if (trigger.Length > 0)
        {
            m_animator!.SetTrigger(trigger);
        }
    }

    public bool UseItem(Humanoid user, ItemDrop.ItemData item)
    {
        return false;
    }

    public void OnSold()
    {
        Say(m_randomSell, "Sell");
        PlayRandomFX(m_randomSellFX);
    }

    public void OnBought()
    {
        Say(m_randomBuy, "Buy");
    }

    private void PlayRandomFX(EffectList fxList)
    {
        if (fxList.m_effectPrefabs == null || fxList.m_effectPrefabs.Length == 0) return;
        var fx = fxList.m_effectPrefabs[UnityEngine.Random.Range(0, fxList.m_effectPrefabs.Length)];
        if (fx.m_prefab == null) return;
        var instance = Object.Instantiate(fx.m_prefab, transform.position, Quaternion.identity);
        var audioSource = instance.GetComponent<AudioSource>();
        if (audioSource != null && AudioMan.instance != null)
        {
            audioSource.outputAudioMixerGroup = AudioMan.instance.m_ambientMixer;
        }
    }
}