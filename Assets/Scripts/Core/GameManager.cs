using System;
using UnityEngine;

public enum TrangThaiGame { MainMenu, DayPrep, DayRunning, DaySummary, GameOver, Victory }

[DefaultExecutionOrder(-100)] // Awake trước các script khác
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private ProductDatabase danhMuc;
    [SerializeField] private TrangThaiGame trangThaiBanDau = TrangThaiGame.DayPrep;

    public ProductDatabase DanhMuc => danhMuc;
    public TrangThaiGame TrangThai { get; private set; }
    public event Action<TrangThaiGame> OnTrangThaiDoi;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        TrangThai = trangThaiBanDau;
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    public void DatTrangThai(TrangThaiGame moi)
    {
        if (TrangThai == moi) return;
        TrangThai = moi;
        OnTrangThaiDoi?.Invoke(moi);
    }
}