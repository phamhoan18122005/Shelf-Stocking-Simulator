using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class OKeLuu
{
    public string duongDan; // đường dẫn trong Hierarchy, dùng để tìm lại đúng ô
    public string ma;
    public string ten;
    public int soLuong;
    public int giaVon;
    public int giaBan;
}

[Serializable]
public class KeLuu
{
    public float x, y, z, goc; // vị trí và góc xoay kệ người chơi đã đặt
    public string loai;        // tên prefab trong Resources/ShelfStocking; trống = KeNho (file lưu cũ)
}

[Serializable]
public class ThungLuu
{
    public string ma;
    public string ten;
    public int giaVon;
    public int giaBan;
    public int soLuong;
    public bool napMo;
    public Vector3 viTri;
    public Quaternion xoay;
}

[Serializable]
public class GiaLuu
{
    public string ma;
    public int gia;
}

[Serializable]
public class SaveData
{
    public int phienBan = SaveSystem.PhienBan;
    public int dayNumber = 1;
    public long currentMoney;
    public long totalLifetimeRevenue;
    public int storeLevel = 1;
    public bool hasDebtWarning;
    public bool endless;
    public string tenCuaHang;
    public long noConLai;   // khoản vay ngân hàng còn phải trả
    public int soKyTraGop;
    public float diemHanhVi = 5f; // file lưu cũ không có trường này: coi như đầy điểm
    public int soKe;
    public List<KeLuu> cacKe = new List<KeLuu>(); // rỗng = file lưu cũ, giữ kệ ban đầu
    public bool coQuay;                    // false = file lưu cũ, quầy thu ngân ở chỗ gốc
    public KeLuu quay = new KeLuu();
    public List<OKeLuu> slots = new List<OKeLuu>();
    public List<ThungLuu> boxes = new List<ThungLuu>();
    public List<GiaLuu> prices = new List<GiaLuu>();

    // Trạng thái trong ngày (lưu đúng thời điểm, kể cả lúc đang mở cửa). File lưu cũ không có: mặc định như sáng sớm.
    public bool dangMoCua;
    public float thoiGianTrongNgay;
    public int doanhThu, chiPhiNhapHang, chiPhiMuaKe;
    public long tienVayNgay, tienMuaDiemNgay;
    public int soKhachDaThanhToan, soKhachBoVe, soKhachMucTieu, soKhachDaVao;
    public int tienThue;
    public bool daThanhToanThue;
    public float diemBiTruHomNay;
    public string mucTieuJson; // tiến độ mục tiêu trong ngày; trống = rút mục tiêu mới
}

/// <summary>Lưu / đọc JSON tại Application.persistentDataPath/savegame.json (GDD mục 12).</summary>
public static class SaveSystem
{
    public const int PhienBan = 1;

    private static string DuongDan => Path.Combine(Application.persistentDataPath, "savegame.json");

    public static bool CoFileLuu() => File.Exists(DuongDan);

    public static void Luu(SaveData du)
    {
        try
        {
            // Ghi ra file tạm rồi thay thế, để mất điện giữa chừng không làm hỏng file cũ
            string tam = DuongDan + ".tmp";
            File.WriteAllText(tam, JsonUtility.ToJson(du, true));
            if (File.Exists(DuongDan)) File.Delete(DuongDan);
            File.Move(tam, DuongDan);
        }
        catch (Exception e)
        {
            Debug.LogError("Khong luu duoc game: " + e.Message);
        }
    }

    /// <summary>Trả về null nếu chưa có file, file hỏng hoặc khác phiên bản (giữ nguyên file, không xóa).</summary>
    public static SaveData Doc()
    {
        try
        {
            if (!File.Exists(DuongDan)) return null;
            SaveData du = JsonUtility.FromJson<SaveData>(File.ReadAllText(DuongDan));
            if (du == null || du.phienBan != PhienBan)
            {
                Debug.LogWarning("File luu khong dung phien ban, bo qua: " + DuongDan);
                return null;
            }
            return du;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Khong doc duoc file luu: " + e.Message);
            return null;
        }
    }

    public static void Xoa()
    {
        try { if (File.Exists(DuongDan)) File.Delete(DuongDan); }
        catch (Exception e) { Debug.LogError("Khong xoa duoc file luu: " + e.Message); }
    }
}
