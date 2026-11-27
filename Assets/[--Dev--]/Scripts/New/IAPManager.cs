using System;
using JetBrains.Annotations;
using MoreMountains.NiceVibrations;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.UI;

public class IAPManager : MonoBehaviour, IStoreListener
{
    public static IAPManager Instance { get; private set; }
    private static IStoreController storeController;
    private static IExtensionProvider storeExtensionProvider;

    public Text _200CoinTxt;
    public Text _300CoinTxt;
    public Text _500CoinTxt;
    public Text _700CoinTxt;
    public Text _1000CoinTxt;




    public Product _200CoinProduct;
    public Product _300CoinProduct;
    public Product _500CoinProduct;
    public Product _700CoinProduct;
    public Product _1000CoinProduct;


    public static string PRODUCT_200_COINS = "coins_200";
    public static string PRODUCT_300_COINS = "coins_300";
    public static string PRODUCT_500_COINS = "coins_500";
    public static string PRODUCT_700_COINS = "coins_700";
    public static string PRODUCT_1000_COINS = "coins_1000";
    public static string PRODUCT_REMOVE_ADS = "remove_ads";

    public RectTransform[] CoinTargetUI;
    public CoinAnimationHelper coinAnimationHelper;

    public GameObject RemoveAdsButton;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        RemoveAdsButton.SetActive(PlayerPrefs.GetInt("RemoveAds", 0) == 0); // Show the Remove Ads button only if ads are not removed
    }

    void Start()
    {
        if (storeController == null)
        {
            Debug.Log("Initializing IAP Manager...");
            Invoke("InitializePurchasing", 1f); // Delay initialization to ensure everything is set up
        }
        else
        {
            _200CoinTxt.text = storeController.products.WithID(PRODUCT_200_COINS)?.metadata.localizedPriceString ?? "N/A";
            _300CoinTxt.text = storeController.products.WithID(PRODUCT_300_COINS)?.metadata.localizedPriceString ?? "N/A";
            _500CoinTxt.text = storeController.products.WithID(PRODUCT_500_COINS)?.metadata.localizedPriceString ?? "N/A";
            _700CoinTxt.text = storeController.products.WithID(PRODUCT_700_COINS)?.metadata.localizedPriceString ?? "N/A";
            _1000CoinTxt.text = storeController.products.WithID(PRODUCT_1000_COINS)?.metadata.localizedPriceString ?? "N/A";

            Debug.Log("IAP Manager already initialized. 1");
        }

    }
    bool HasInternet()
    {
        return Application.internetReachability != NetworkReachability.NotReachable;
    }


    public void InitializePurchasing()
    {
        if (!HasInternet())
        {
            return;
        }

        if (IsInitialized())
        {
            Debug.Log("Purchasing is already initialized. 2");
            return;
        }

        var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());

        builder.AddProduct(PRODUCT_200_COINS, ProductType.Consumable);
        builder.AddProduct(PRODUCT_300_COINS, ProductType.Consumable);
        builder.AddProduct(PRODUCT_500_COINS, ProductType.Consumable);
        builder.AddProduct(PRODUCT_700_COINS, ProductType.Consumable);
        builder.AddProduct(PRODUCT_1000_COINS, ProductType.Consumable);
        builder.AddProduct(PRODUCT_REMOVE_ADS, ProductType.NonConsumable);

        UnityPurchasing.Initialize(this, builder);

    }
    void BuyProductID(string productId)
    {
        if (!HasInternet())
        {
            StaticData.MassageAction?.Invoke("No internet connection");
            return;
        }

        if (storeController != null)
        {
            Product product = storeController.products.WithID(productId);
            if (product != null && product.availableToPurchase)
            {
                storeController.InitiatePurchase(product);
            }
        }
    }


    public void Buy200Coins() // Call this method when the user clicks the "Buy 200 Coins" button
    {
        if (!HasInternet())
        {
            StaticData.MassageAction?.Invoke("No internet connection");
            return;
        }


        if (StaticData.IsSleekVibrationEnabled)
            MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
        StaticData.BtnClickSoundAction?.Invoke();

        if (storeController == null)
        {
            Debug.LogWarning("Purchase failed: IAP Manager is not initialized.");
            StaticData.MassageAction?.Invoke("Purchase failed!");
            return;
        }
        BuyProductID(PRODUCT_200_COINS);
    }

    public void Buy300Coins() // Call this method when the user clicks the "Buy 300 Coins" button
    {
        if (!HasInternet())
        {
            StaticData.MassageAction?.Invoke("No internet connection");
            return;
        }
        if (StaticData.IsSleekVibrationEnabled)
            MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
        StaticData.BtnClickSoundAction?.Invoke();

        if (storeController == null)
        {
            Debug.LogWarning("Purchase failed: IAP Manager is not initialized.");
            StaticData.MassageAction?.Invoke("Purchase failed!");
            return;
        }
        BuyProductID(PRODUCT_300_COINS);
    }

    public void Buy500Coins() // Call this method when the user clicks the "Buy 500 Coins" button
    {
        if (!HasInternet())
        {
            StaticData.MassageAction?.Invoke("No internet connection");
            return;
        }
        if (StaticData.IsSleekVibrationEnabled)
            MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
        StaticData.BtnClickSoundAction?.Invoke();

        if (storeController == null)
        {
            Debug.LogWarning("Purchase failed: IAP Manager is not initialized.");
            StaticData.MassageAction?.Invoke("Purchase failed");
            return;
        }
        BuyProductID(PRODUCT_500_COINS);
    }

    public void Buy700Coins() // Call this method when the user clicks the "Buy 700 Coins" button
    {
        if (!HasInternet())
        {
            StaticData.MassageAction?.Invoke("No internet connection");
            return;
        }
        if (StaticData.IsSleekVibrationEnabled)
            MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
        StaticData.BtnClickSoundAction?.Invoke();

        if (storeController == null)
        {
            Debug.LogWarning("Purchase failed: IAP Manager is not initialized.");
            StaticData.MassageAction?.Invoke("Purchase failed!");
            return;
        }
        BuyProductID(PRODUCT_700_COINS);
    }

    public void Buy1000Coins() // Call this method when the user clicks the "Buy 1000 Coins" button
    {
        if (!HasInternet())
        {
            StaticData.MassageAction?.Invoke("No internet connection");
            return;
        }
        if (StaticData.IsSleekVibrationEnabled)
            MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
        StaticData.BtnClickSoundAction?.Invoke();

        if (storeController == null)
        {
            Debug.LogWarning("Purchase failed: IAP Manager is not initialized.");
            StaticData.MassageAction?.Invoke("Purchase failed!");
            return;
        }
        BuyProductID(PRODUCT_1000_COINS);
    }

    public void BuyRemoveAds() // Call this method when the user clicks the "Remove Ads" button
    {


        if (!HasInternet())
        {
            StaticData.MassageAction?.Invoke("No internet connection");
            return;
        }
        if (StaticData.IsSleekVibrationEnabled)
            MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
        StaticData.BtnClickSoundAction?.Invoke();

        if (storeController == null)
        {
            Debug.LogWarning("Purchase failed: IAP Manager is not initialized.");
            StaticData.MassageAction?.Invoke("Purchase failed!");
            return;
        }
        BuyProductID(PRODUCT_REMOVE_ADS);
    }

    bool IsInitialized()
    {
        // Only say we are initialized if both the Purchasing references are set.
        return storeController != null && storeExtensionProvider != null;
    }


    public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
    {
        Debug.Log("IAP Manager initialized successfully.");
        storeController = controller;
        storeExtensionProvider = extensions;

        _200CoinProduct = storeController.products.WithID(PRODUCT_200_COINS);

        if (_200CoinProduct != null && _200CoinProduct.availableToPurchase)
        {
            PlayerPrefs.SetString("Product_200_Coins_Price", _200CoinProduct.metadata.localizedPriceString);
            _200CoinTxt.text = _200CoinProduct.metadata.localizedPriceString;
        }

        _300CoinProduct = storeController.products.WithID(PRODUCT_300_COINS);
        if (_300CoinProduct != null && _300CoinProduct.availableToPurchase)
        {
            PlayerPrefs.SetString("Product_300_Coins_Price", _300CoinProduct.metadata.localizedPriceString);
            _300CoinTxt.text = _300CoinProduct.metadata.localizedPriceString;
        }

        _500CoinProduct = storeController.products.WithID(PRODUCT_500_COINS);
        if (_500CoinProduct != null && _500CoinProduct.availableToPurchase)
        {
            PlayerPrefs.SetString("Product_500_Coins_Price", _500CoinProduct.metadata.localizedPriceString);
            _500CoinTxt.text = _500CoinProduct.metadata.localizedPriceString;
        }

        _700CoinProduct = storeController.products.WithID(PRODUCT_700_COINS);
        if (_700CoinProduct != null && _700CoinProduct.availableToPurchase)
        {
            PlayerPrefs.SetString("Product_700_Coins_Price", _700CoinProduct.metadata.localizedPriceString);
            _700CoinTxt.text = _700CoinProduct.metadata.localizedPriceString;
        }

        _1000CoinProduct = storeController.products.WithID(PRODUCT_1000_COINS);
        if (_1000CoinProduct != null && _1000CoinProduct.availableToPurchase)
        {
            PlayerPrefs.SetString("Product_1000_Coins_Price", _1000CoinProduct.metadata.localizedPriceString);
            _1000CoinTxt.text = _1000CoinProduct.metadata.localizedPriceString;
        }
    }

    public void OnInitializeFailed(InitializationFailureReason error)
    {
        // LevelPlayManager.Instance.lastInterstitialTime = DateTime.Now;
        Debug.LogWarning("IAP Manager initialization failed: " + error.ToString());
    }

    public void OnInitializeFailed(InitializationFailureReason error, string message = null)
    {
        // GameStartupManager.lastInterstitialTime = DateTime.Now;

        Debug.LogWarning("IAP Manager initialization failed: " + error.ToString() + " - " + message);
    }

    public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
    {
        Debug.Log("Purchase successful: " + args.purchasedProduct.definition.id);
        if (args.purchasedProduct.definition.id == PRODUCT_200_COINS)
        {
            coinAnimationHelper.PlayCoinAnimation(CoinTargetUI[0].position, 200);
            StaticData.GameCoin += 200; // Add 200 coins to the player's total
            Debug.Log("Coins Purchased! 200 coins added.");
        }
        else if (args.purchasedProduct.definition.id == PRODUCT_300_COINS)
        {
            coinAnimationHelper.PlayCoinAnimation(CoinTargetUI[1].position, 300);

            StaticData.GameCoin += 300; // Add 300 coins to the player's total
            Debug.Log("Coins Purchased! 300 coins added.");

        }
        else if (args.purchasedProduct.definition.id == PRODUCT_500_COINS)
        {
            coinAnimationHelper.PlayCoinAnimation(CoinTargetUI[2].position, 500);

            StaticData.GameCoin += 500; // Add 500 coins to the player's total
            Debug.Log("Coins Purchased! 500 coins added.");

        }
        else if (args.purchasedProduct.definition.id == PRODUCT_700_COINS)
        {
            coinAnimationHelper.PlayCoinAnimation(CoinTargetUI[3].position, 700);

            StaticData.GameCoin += 700; // Add 700 coins to the player's total
            Debug.Log("Coins Purchased! 700 coins added.");

        }
        else if (args.purchasedProduct.definition.id == PRODUCT_1000_COINS)
        {
            coinAnimationHelper.PlayCoinAnimation(CoinTargetUI[4].position, 1000);

            StaticData.GameCoin += 1000; // Add 1000 coins to the player's total
            Debug.Log("Coins Purchased! 1000 coins added.");

        }


        if (args.purchasedProduct.definition.id == PRODUCT_REMOVE_ADS)
        {
            PlayerPrefs.SetInt("RemoveAds", 1);
            PlayerPrefs.Save();
            RemoveAdsButton.SetActive(PlayerPrefs.GetInt("RemoveAds", 0) == 0); // Show the Remove Ads button only if ads are not removed
            StaticData.RemoveAdCallBackAction?.Invoke();
        }

        Debug.Log("Coins Purchased!");
        // GameStartupManager.lastInterstitialTime = DateTime.Now;

        StaticData.CoinTxtUpdateAction?.Invoke(); // Update the coin display

        return PurchaseProcessingResult.Complete;
    }

    public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
    {
        // LevelPlayManager.Instance.lastInterstitialTime = DateTime.Now;
        Debug.LogWarning("Purchase failed: " + product.definition.id + " - " + failureReason.ToString());
        StaticData.MassageAction?.Invoke("Purchase failed!");
    }
}
