using UnityEngine;
using UnityEngine.Tilemaps;

public class BackgroundManager : MonoBehaviour
{
    public enum SkinType
    {
        Basic,
        Cloud
    }
    private SkinType skin = SkinType.Basic;
    public SkinType Skin
    {
        get => skin;
        set => skin = value;
    }

    [Header("벽 타일 오브젝트")] public GameObject WallObjectGrid;
    [Header("배경 타일 오브젝트")] public GameObject BackgroundGrid;

    [Header("기본 벽 스킨")] public TilemapRenderer TileRenderer1;
    [Header("구름 벽 스킨")] public TilemapRenderer TileRenderer2;

    [Header("기본 배경 스킨")] public Grid BackgroundRenderer1;
    [Header("구름 배경 스킨")] public Grid BackgroundRenderer2;

    void Start()
    {
        GameManager.I.OnBackgroundSkinChanged += SetBasicBackgroundSkin;
        SetBasicBackgroundSkin(Skin);
    }

    public void SetBasicBackgroundSkin(SkinType newSkin)
    {
        switch (newSkin)
        {
            case SkinType.Basic:
                TileRenderer2.gameObject.SetActive(true);
                BackgroundRenderer2.gameObject.SetActive(true);

                TileRenderer2.gameObject.SetActive(false);
                BackgroundRenderer2.gameObject.SetActive(false);
                break;
            case SkinType.Cloud:
                TileRenderer2.gameObject.SetActive(false);
                BackgroundRenderer2.gameObject.SetActive(false);

                TileRenderer2.gameObject.SetActive(true);
                BackgroundRenderer2.gameObject.SetActive(true);
                break;
            default:
                TileRenderer2.gameObject.SetActive(true);
                BackgroundRenderer2.gameObject.SetActive(true);

                TileRenderer2.gameObject.SetActive(false);
                BackgroundRenderer2.gameObject.SetActive(false);
                break;
        }
    }
}
