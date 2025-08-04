using PlayFab;
using PlayFab.ClientModels;
using System;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using System.Globalization;
using UnityEngine.Events;

public class GigosPlayFabLogin : MonoBehaviour
{
    public static GigosPlayFabLogin instance;
    [Header("Playfab Player Info (dont modify!)")]
    public string PlayFabID;
    public string Token;
    public string ID;
    public int Currency;
    public List<string> OwnedItems;
    [Space]
    [Header("Title News (dont modify!)")]
    public string NewsTitle;
    public string NewsDate;
    public string NewsDescription;
    [Space]
    [Header("Ban Properties (dont modify!)")]
    public string BanReason;
    public int BanDuration;
    public bool IsBanPermanent;
    [Space]
    [Header("Properties")]
    public string CurrencyID;
    public string DefaultUsernameStart;
    public bool SetNameToMetaUsername = false;
    [Header("Moderator related properties")]
    public string ModeratorItem;
    public bool IsModerator;
    [Header("Special Items")]
    public string SpecialItemsCatalog;
    public List<GameObject> EnableItems;
    public List<GameObject> DisableItems;
    [Space]
    [Header("Events")]
    [Space]
    public UnityEvent PlayerLogin;
    public UnityEvent PlayerBanned;
    public UnityEvent TitleNewsGot;
    public UnityEvent AccountInfoGot;
    public UnityEvent InventoryGot;

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        StartLogin();
    }

    private void Update()
    {
        if (PhotonNetwork.InRoom)
        {
            if (PhotonNetwork.LocalPlayer.CustomProperties["PlayFabID"] == null)
            {
                ExitGames.Client.Photon.Hashtable ht = new ExitGames.Client.Photon.Hashtable() { ["PlayFabID"] = PlayFabID };
                PhotonNetwork.SetPlayerCustomProperties(ht);
            }
        }
    }

    public void StartLogin()
    {
        PlayFabClientAPI.LoginWithCustomID(new LoginWithCustomIDRequest()
        {
            CustomId = SystemInfo.deviceUniqueIdentifier,
            CreateAccount = true,
            InfoRequestParameters = new GetPlayerCombinedInfoRequestParams()
            {
                GetPlayerProfile = true
            }
        }, LoginSuccess, OnError);
    }

    private void LoginSuccess(LoginResult result)
    {
        Debug.Log("Login Succeded!");
        PlayerLogin.Invoke();
        PlayFabClientAPI.GetAccountInfo(new GetAccountInfoRequest(), AccountInfoSuccess, OnError);
        PlayFabClientAPI.GetUserInventory(new GetUserInventoryRequest(), UserInventorySuccess, OnError);
        PlayFabClientAPI.GetTitleNews(new GetTitleNewsRequest(), GetTitleNewsSuccess, OnError);
    }

    private void UserInventorySuccess(GetUserInventoryResult result)
    {
        Currency = result.VirtualCurrency[CurrencyID];
        OwnedItems.Clear();
        foreach (ItemInstance item in result.Inventory)
        {
            OwnedItems.Add(item.ItemId);

            if (item.ItemId == ModeratorItem)
            {
                IsModerator = true;
            }

            if (item.CatalogVersion == SpecialItemsCatalog)
            {
                foreach (GameObject enable in EnableItems)
                {
                    if (enable.name == item.ItemId)
                    {
                        enable.SetActive(true);
                    }
                }

                foreach (GameObject disable in DisableItems)
                {
                    if (disable.name == item.ItemId)
                    {
                        disable.SetActive(false);
                    }
                }
            }
        }
        AccountInfoGot.Invoke();
    }

    private void GetTitleNewsSuccess(GetTitleNewsResult result)
    {
        DateTime date = result.News[0].Timestamp.Date;
        string[] months = new string[] { "Janurary", "Feburary", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };
        NewsTitle = result.News[0].Title;
        NewsDate = months[date.Month - 1] + " " + date.Day + ", " + date.Year;
        NewsDescription = result.News[0].Body;
        TitleNewsGot.Invoke();
    }

    private void AccountInfoSuccess(GetAccountInfoResult result)
    {
        PlayFabID = result.AccountInfo.PlayFabId;
        AccountInfoGot.Invoke();
        if (!PlayerPrefs.HasKey("username"))
        {
            NetworkManager.Instance.SetPlayerName(DefaultUsernameStart + UnityEngine.Random.Range(1000, 9999));
        }
    }

    private void OnError(PlayFabError error)
    {
        Debug.LogError(error.Error);
        if (error.Error == PlayFabErrorCode.AccountBanned)
        {
            PlayerBanned.Invoke();
            foreach (var item in error.ErrorDetails)
            {
                BanReason = item.Key;
                if (item.Value[0] == "Indefinite")
                {
                    IsBanPermanent = true;
                }
                else
                {
                    IsBanPermanent = false;
                    string playFabTime = item.Value[0];
                    DateTime unityTime;
                    try
                    {
                        unityTime = DateTime.ParseExact(playFabTime, "yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
                        TimeSpan timeLeft = unityTime.Subtract(DateTime.UtcNow);
                        int hoursLeft = (int)timeLeft.TotalHours;
                        BanDuration = hoursLeft;
                    }
                    catch (FormatException ex)
                    {
                        Debug.LogErrorFormat("Failed to parse PlayFab time '{0}': {1}", playFabTime, ex.Message);
                        BanDuration = 0;
                    }
                }
            }
        }
        else
        {
            StartLogin();
        }
    }
}
