using UnityEngine;
using UnityEngine.Tilemaps;

public class BackgroundManager : MonoBehaviour
{
    #region Setting Values
    /* <-- 배경 스킨 종류 --> */
    public enum SkinType
    {
        Basic,
        Cloud
    }
    private SkinType skin = SkinType.Basic;

    /* <-- 배경 스킨 오브젝트(하이어라키 오브젝트) --> */
    [Header("기본 벽 스킨")] public TilemapRenderer TileRenderer1;
    [Header("구름 벽 스킨")] public TilemapRenderer TileRenderer2;

    [Header("기본 배경 스킨")] public Grid BackgroundRenderer1;
    [Header("구름 배경 스킨")] public Grid BackgroundRenderer2;
    #endregion

    #region Property
    public SkinType Skin
    {
        get => skin;
        set => skin = value;
    }
    #endregion

    #region MonoBehaviour
    void Start()
    {
        Skin = (SkinType)GameManager.I.PlatformSkin;
        GameManager.I.OnBackgroundSkinChanged += SetBasicBackgroundSkin;
        SetBasicBackgroundSkin(Skin);
    }
    #endregion

    #region Switch Skin Func

    /// <summary>
    /// 선택된 스킨 오브젝트를 활성화하고 외의 스킨 오브젝트를 비활성화하는 함수
    /// </summary>
    /// <param name="newSkin"></param>
    public void SetBasicBackgroundSkin(SkinType newSkin)
    {
        Skin = newSkin;
        switch (newSkin)
        {
            case SkinType.Basic:
                TileRenderer1.gameObject.SetActive(true);
                BackgroundRenderer1.gameObject.SetActive(true);

                TileRenderer2.gameObject.SetActive(false);
                BackgroundRenderer2.gameObject.SetActive(false);
                break;
            case SkinType.Cloud:
                TileRenderer1.gameObject.SetActive(false);
                BackgroundRenderer1.gameObject.SetActive(false);

                TileRenderer2.gameObject.SetActive(true);
                BackgroundRenderer2.gameObject.SetActive(true);
                break;
            default:
                TileRenderer1.gameObject.SetActive(true);
                BackgroundRenderer1.gameObject.SetActive(true);

                TileRenderer2.gameObject.SetActive(false);
                BackgroundRenderer2.gameObject.SetActive(false);
                break;
        }
    }
    #endregion
}
