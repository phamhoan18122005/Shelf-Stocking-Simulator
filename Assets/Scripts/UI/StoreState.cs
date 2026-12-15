
using System.Collections.Generic;
using UnityEngine;

namespace SupermarketWorldUI
{
    public class StoreState : MonoBehaviour
    {
        public static StoreState Instance;

        public int balance = 2500;
        public int taxDue = 150;
        public int sales = 0;

        public List<Product> products = new List<Product>();
        public bool DangKetNoiGameCu { get; private set; }

        // Tạo sản phẩm ngay trong Unity Editor
        void Reset()
        {
            InitializeProducts();
        }

        // Tạo sản phẩm nếu danh sách đang trống
        void OnValidate()
        {
            if (products == null || products.Count == 0)
            {
                InitializeProducts();
            }
        }

        void InitializeProducts()
        {
            if (products == null)
                products = new List<Product>();

            if (products.Count > 0)
                return;

            string[] names =
            {
                "Kimpab", "Mango", "Noodle2", "Sushi",
                "Strawberry", "Beef", "LaundryDetergent",
                "Noodle1", "LaundryWater", "Pork",
                "Snack2", "Snack1", "OrangeJuice",
                "Vegetable", "Milk", "MouthWash"
            };

            int[] prices =
            {
                8, 5, 4, 12,
                6, 20, 18,
                4, 14, 17,
                5, 4, 7,
                6, 8, 11
            };

            for (int i = 0; i < names.Length; i++)
            {
                products.Add(new Product(names[i], prices[i]));
            }
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Không ghi đè sản phẩm đã cấu hình
            if (products == null || products.Count == 0)
            {
                InitializeProducts();
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void KetNoiGameCu(MayTinhTuongTac mayTinh)
        {
            if (mayTinh == null) return;

            DangKetNoiGameCu = true;
            products.Clear();
            foreach (MayTinhTuongTac.SanPham sanPham in mayTinh.DanhMuc)
            {
                products.Add(new Product(sanPham.maSanPham, sanPham.ten,
                    sanPham.giaMoiThung, sanPham.giaBanLe, sanPham.soLuongMoiThung, sanPham.model) { icon = sanPham.icon });
            }

            CapNhatTuGameCu();
        }

        public void CapNhatTuGameCu()
        {
            if (!DangKetNoiGameCu) return;

            QuanLyNgayMot quanLy = QuanLyNgayMot.Instance;
            if (quanLy == null) return;

            balance = quanLy.SoDu;
            taxDue = quanLy.TienThueConNo;
            sales = quanLy.DoanhThu;

            ODatHang[] cacO = FindObjectsByType<ODatHang>();
            foreach (Product sanPham in products)
            {
                sanPham.quantity = 0;
                foreach (ODatHang o in cacO)
                    if (o.MaSanPham == sanPham.productID)
                        sanPham.quantity += o.SoLuongHienTai;
            }
        }

        public bool DatHangGameCu(Dictionary<int, int> soThungTheoSanPham, out string ketQua)
        {
            QuanLyNgayMot quanLy = QuanLyNgayMot.Instance;
            if (!DangKetNoiGameCu || quanLy == null)
            {
                ketQua = "Hệ thống đặt hàng chưa sẵn sàng.";
                return false;
            }

            var donHang = new List<QuanLyNgayMot.MatHangDat>();
            foreach (var muc in soThungTheoSanPham)
            {
                if (muc.Key < 0 || muc.Key >= products.Count || muc.Value <= 0) continue;
                Product p = products[muc.Key];
                donHang.Add(new QuanLyNgayMot.MatHangDat
                {
                    ma = p.productID,
                    ten = p.name,
                    giaVonMoiMon = p.giaMoiThung / Mathf.Max(1, p.soLuongMoiThung),
                    giaBanLe = p.giaBanLe,
                    soThung = muc.Value,
                    soLuongMoiThung = p.soLuongMoiThung,
                    model = p.model
                });
            }

            bool thanhCong = quanLy.DatHang(donHang, out ketQua);
            CapNhatTuGameCu();
            return thanhCong;
        }

        public bool ThanhToanThueGameCu(out string ketQua)
        {
            QuanLyNgayMot quanLy = QuanLyNgayMot.Instance;
            if (!DangKetNoiGameCu || quanLy == null)
            {
                ketQua = "Hệ thống tài chính chưa sẵn sàng.";
                return false;
            }

            bool thanhCong = quanLy.ThanhToanTienThue(out ketQua);
            CapNhatTuGameCu();
            return thanhCong;
        }
    }
}
