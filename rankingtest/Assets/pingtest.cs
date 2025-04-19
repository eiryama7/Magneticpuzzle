using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public class PingTest : MonoBehaviour
{
    public string ipAddressOrDomain = "eiryama7.xsrv.jp"; // ここにPingを打ちたいIPアドレスまたはドメイン名を入力
    public TextMeshProUGUI pingResultText; // Ping結果を表示するためのUI Textコンポーネント

    private void Start()
    {
        // IPアドレスやドメイン名の形式を確認する
        if (IsValidIPAddressOrDomain(ipAddressOrDomain))
        {
            StartCoroutine(SendPing());
        }
        else
        {
            pingResultText.text = "Incorrectly formatted IP address or domain.";
        }
    }

    private IEnumerator SendPing()
    {
        while (true)
        {
            Ping ping = new Ping(ipAddressOrDomain);

            while (!ping.isDone)
            {
                yield return null;
            }

            DisplayPingResult(ping.time);

            // 1秒ごとにPingを送信
            yield return new WaitForSeconds(1);
        }
    }

    private void DisplayPingResult(int pingTime)
    {
        if (pingTime >= 0)
        {
            pingResultText.text = "Ping: " + pingTime + " ms";
        }
        else
        {
            pingResultText.text = "Ping failed.";
        }
    }

    private bool IsValidIPAddressOrDomain(string ipAddressOrDomain)
    {
        // IPアドレスの形式チェック
        System.Net.IPAddress ip;
        if (System.Net.IPAddress.TryParse(ipAddressOrDomain, out ip))
        {
            return true;
        }

        // ドメイン名の形式チェック
        return System.Uri.CheckHostName(ipAddressOrDomain) != System.UriHostNameType.Unknown;
    }
}