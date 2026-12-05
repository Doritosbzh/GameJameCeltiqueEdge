using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class Card : MonoBehaviour
{
    #region Variables
    private const string BackAddress = "back";
    private const string FrontAddressFormat = "{0}";

    [SerializeField] private Renderer frontRenderer;
    [SerializeField] private Renderer backRenderer;

    private AsyncOperationHandle<Texture2D> _frontHandle;
    private AsyncOperationHandle<Texture2D> _backHandle;

    [SerializeField] private uint _number;

    public uint Number
    {
        get => _number;
        private set
        {
            _number = value;
            if (_number == 0 || _number > 10)
                return;
            ApplyFrontTexture();
        }
    }
    #endregion //Variables


    #region Functions
    #region Initialization
    private void Awake()
    {
        ApplyBackTexture();
        Initialize(7);
    }

    public void Initialize(uint number)
    {
        Number = number;
    }

    private void OnDestroy()
    {
        Release(ref _frontHandle);
        Release(ref _backHandle);

        // Accessing .material creates a per-renderer copy, which we have to destroy
        if (frontRenderer) Destroy(frontRenderer.material);
        if (backRenderer) Destroy(backRenderer.material);
    }
    #endregion //Initialization

    #region Cosmetics
    private void ApplyFrontTexture()
    {
        // Drop the previous front before loading the new one
        frontRenderer.material.mainTexture = null;
        Release(ref _frontHandle);

        _frontHandle = Addressables.LoadAssetAsync<Texture2D>(string.Format(FrontAddressFormat, _number));
        ApplyWhenLoaded(_frontHandle, () => _frontHandle, frontRenderer);
    }

    private void ApplyBackTexture()
    {
        Release(ref _backHandle);

        _backHandle = Addressables.LoadAssetAsync<Texture2D>(BackAddress);
        ApplyWhenLoaded(_backHandle, () => _backHandle, backRenderer);
    }

    private void ApplyWhenLoaded(AsyncOperationHandle<Texture2D> handle,
        Func<AsyncOperationHandle<Texture2D>> currentHandle, Renderer target)
    {
        handle.Completed += loaded =>
        {
            // Ignore results that arrive after the card was destroyed or its number changed
            if (!this || !loaded.Equals(currentHandle()))
                return;

            if (loaded.Status == AsyncOperationStatus.Succeeded)
                target.material.mainTexture = loaded.Result;
            else
                Debug.LogError($"Failed to load a texture for card {_number}", this);
        };
    }

    private static void Release(ref AsyncOperationHandle<Texture2D> handle)
    {
        if (handle.IsValid())
            Addressables.Release(handle);

        handle = default;
    }
    #endregion //Cosmetics


    #region Validations
#if UNITY_EDITOR
    private void OnValidate()
    {
        // Only load during Play mode, and only for cards in a scene (not prefab assets)
        if (!Application.isPlaying || !gameObject.scene.IsValid())
            return;

        Number = _number; // goes through the setter
    }
#endif
    #endregion //Validations
    #endregion //Functions
}