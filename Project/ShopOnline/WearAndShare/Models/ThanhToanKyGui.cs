namespace WearAndShare.Models
{
    using System;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;

    [Table("ThanhToanKyGui")]
    public class ThanhToanKyGui
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int MaThanhToan { get; set; }

        public int productId { get; set; }

        [Required]
        [StringLength(50)]
        public string invoinceNo { get; set; }

        [Required]
        [StringLength(100)]
        public string userName { get; set; }

        [Column(TypeName = "decimal")]
        public decimal SoTienBan { get; set; }

        [Column(TypeName = "decimal")]
        public decimal TienChietKhau { get; set; }

        [Column(TypeName = "decimal")]
        public decimal SoTienNguoiGuiNhan { get; set; }

        public DateTime NgayTao { get; set; }

        public DateTime? NgayThanhToan { get; set; }

        public int TrangThai { get; set; }

        [StringLength(100)]
        public string NguoiThanhToan { get; set; }
    }
}