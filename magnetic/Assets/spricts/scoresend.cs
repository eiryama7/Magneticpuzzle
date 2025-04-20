using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
public class RankingSystem : MonoBehaviour
{
    [Header("接続設定")]
    [SerializeField] private string postUrl = "https://eiryama7.xsrv.jp/post_score.php";
    [SerializeField] private string maxScoreUrl = "https://eiryama7.xsrv.jp/get_score.php";

    [Header("UI設定")]
    [SerializeField] private TMP_InputField nameInputField;
    [SerializeField] private TextMeshProUGUI maxScoreText;
    [SerializeField] private int testScore = 100000;
    [SerializeField] private string stageName = "1-1";
    [SerializeField] private Button sendButton;
    [SerializeField] private TextMeshProUGUI sendButtonText;
    [SerializeField] private TextMeshProUGUI yourScoreText;
    private void Start()
    {
        netscore();
    }
    
    // スコア送信
    public void SendScore()
    {
        if (string.IsNullOrEmpty(nameInputField.text))
        {
            Debug.LogWarning("名前を入力してください");
            return;
        }
        
        StartCoroutine(PostScore(nameInputField.text, (int)(PlayerControler.weights*100)));
    }

    // 最高スコア取得
    public void LoadMaxScore()
    {
        StartCoroutine(netscore());
        //StartCoroutine(getScore());
        yourScoreText.text = "あなたのスコア: " + PlayerControler.weights.ToString("F2") + "/" + PlayerControler.MaxWeight + "kg";
    }

    private IEnumerator PostScore(string name, int score)
    {
        WWWForm form = new WWWForm();
        form.AddField("name", name);
        form.AddField("score", score);
        form.AddField("game_id", stageName);

        using (UnityWebRequest www = UnityWebRequest.Post(postUrl, form))
        {
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"送信成功: {www.downloadHandler.text}");
                sendButton.interactable = false;
                sendButtonText.text = "送信済み";
                LoadMaxScore(); // 送信後に最新情報を取得
            }
            else
            {
                Debug.LogError($"送信失敗: {www.error} (コード: {www.responseCode})");
            }
        }
    }

    [System.Serializable]
    private class ScoreData
    {
        public string name;
        public int score;
        public string stagename;
    }

    [System.Serializable]
    private class ScoreDataWrapper
    {
        public ScoreData[] items;
    }
   public IEnumerator netscore()
   {
       WWWForm form = new WWWForm();
       form.AddField("game_id", stageName);
       // UnityWebRequestを作成してURL_SELECTのページにアクセス
       using (UnityWebRequest www = UnityWebRequest.Post("https://eiryama7.xsrv.jp/get_score.php", form))
       {
                yield return www.SendWebRequest();
              if (www.result == UnityWebRequest.Result.Success)
              {
                  string data = www.downloadHandler.text;

                  // HTMLエンコードされた文字列をデコード
                  string decodedData = System.Web.HttpUtility.HtmlDecode(data);
                  testdecode(decodedData);
                  Debug.Log(decodedData);
              }
              else
              {
                Debug.LogError($"送信失敗: {www.error} (コード: {www.responseCode})");
              }
       }
   }

   public IEnumerator getScore()
   {
       using (UnityWebRequest www = UnityWebRequest.Get("https://eiryama7.xsrv.jp/get_score2.php"))
       {
           yield return www.SendWebRequest();
           if (www.result == UnityWebRequest.Result.Success)
           {
               string data = www.downloadHandler.text;
               string decodedData = System.Web.HttpUtility.HtmlDecode(data);
               Debug.Log(decodedData);
           }
           else
           {
               Debug.LogError("エラー: " + www.error);
           }
       }
   }
   private void testdecode(string jsonData)
   {
       maxScoreText.text = null;
       ScoreData[] scores = JsonUtility.FromJson<ScoreDataWrapper>("{\"items\":" + jsonData + "}").items;
       for (int i = 0; i < scores.Length; i++)
       {
           Debug.Log($"Name: {scores[i].name}, Score: {scores[i].score}");
           maxScoreText.text += (i+1) +"位　" + $"{scores[i].name} : {(float)scores[i].score / 100 + "Kg"} \n";
       }
   }
}
