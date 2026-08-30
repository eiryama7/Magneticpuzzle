using UnityEngine;
using UnityEngine.EventSystems;


// Unityシーンとの互換性を守るため、既存のクラス名「GameButtonManeger」は変更していません。
public class GameButtonManeger : MonoBehaviour
{
    [Header("ノーマルボタンスプライン")]
    [SerializeField] private Sprite nomal_button_sprite;
    [SerializeField] private Sprite arund_button_sprite;
    [SerializeField] private Sprite nomal_button_2_sprite;
    [SerializeField] private Sprite arund_button_2_sprite;
    [SerializeField] private Sprite electronic_button_sprite;
    [Header("選択時ボタン")]
    [SerializeField] Sprite selectnormal;
    [SerializeField] Sprite selectarund;
    [SerializeField] private Sprite selectelectronic;
    [SerializeField] Sprite selectnormal_2;
    [SerializeField] Sprite selectarund_2;
    [Header("オブジェクトカラー")] 
    [SerializeField] private Material Claernomal;
    [SerializeField] private Material Cleararund;
    [SerializeField] private Material Clearnomal2;
    [SerializeField] private Material Cleararund2;
    [Header("電磁石関連")]
    [SerializeField] private Sprite Onsprite;
    [SerializeField] private Sprite Offsprite;
    [SerializeField] private GameObject E_OnOffButton;
    private UnityEngine.UI.Image E_OnOffButtonImage;
    GameObject BeforeButton;
    Sprite BeforeButtonImage;
    // Start is called before the first frame update
    void Start()
    {
        if (E_OnOffButton != null)
        {
            E_OnOffButtonImage = E_OnOffButton.GetComponent<UnityEngine.UI.Image>();
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (UIInputFocusGuard.IsTextInputFocused)
        {
            return;
        }

        // 右クリックはカメラ移動に使うため、選択解除はEscだけで行います。
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CanselButtons();
        }

        if (E_OnOffButtonImage == null)
        {
            return;
        }

        if (PlayerControler.electromagnetic == true)
        {
            E_OnOffButtonImage.sprite = Onsprite;       
        }
        else
        {
            E_OnOffButtonImage.sprite = Offsprite;
        }
    }

    public void Buttons()
    {
        CanselButtons();
        GameObject OnButton = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (OnButton == null || !OnButton.TryGetComponent(out UnityEngine.UI.Image button))
        {
            return;
        }

        GameButtonUI buttonUI = new GameButtonUI(nomal_button_sprite, selectnormal, OnButton.name);
        if (OnButton.name == "nomal1")
        {
            buttonUI = new GameButtonUI(nomal_button_sprite, selectnormal, OnButton.name);
        }
        else if (OnButton.name == "nomal2")
        {
            buttonUI = new GameButtonUI(nomal_button_2_sprite, selectnormal_2, OnButton.name);
        }
        else if (OnButton.name == "around")
        {
            buttonUI = new GameButtonUI(arund_button_sprite, selectarund, OnButton.name);
        }
        else if (OnButton.name == "around2")
        {
            buttonUI = new GameButtonUI(arund_button_2_sprite, selectarund_2, OnButton.name);
        }
        else if (OnButton.name == "electronic1")
        {
            buttonUI = new GameButtonUI(electronic_button_sprite, selectelectronic, OnButton.name);
        }
        BeforeButton = OnButton;
        BeforeButtonImage = buttonUI.ButtonImage;
        button.sprite = buttonUI.OnButtonImage;
    }
    public void  CanselButtons()
    {
        if (BeforeButton != null)
        {
            if (BeforeButton.TryGetComponent(out UnityEngine.UI.Image image))
            {
                image.sprite = BeforeButtonImage;
            }

            BeforeButton = null;
            BeforeButtonImage = null;
        }
    }

    // 新しく呼ぶコードでは正しい綴りを使えるよう、既存メソッドと共存する別名を用意します。
    public void CancelButtons()
    {
        CanselButtons();
    }
}
