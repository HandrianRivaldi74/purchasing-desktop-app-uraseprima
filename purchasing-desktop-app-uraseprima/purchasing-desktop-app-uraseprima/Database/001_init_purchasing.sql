-- ============================================================================
-- Aplikasi Purchasing (Purchasing_UP) - PT. Urase Prima
-- Skema Database Pusat: `purchasing`
-- Kompatibel: MariaDB 10.1.38 (InnoDB, utf8mb4_unicode_ci)
-- Tahap 0: Fondasi Database Multi-Gudang (OBAT, ENG, WH)
-- ============================================================================

CREATE DATABASE IF NOT EXISTS `purchasing`
  DEFAULT CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE `purchasing`;

-- ----------------------------------------------------------------------------
-- 1. Konfigurasi 3 Gudang (pur_gudang_config)
--    Catatan: Berdasarkan dump SQL aktual, OBAT (go_*) dan ENG (gudangengineering)
--    berada di dalam database `gudang` pada server 192.104.30.224:3306.
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS `pur_gudang_config` (
    `kode_gudang`            VARCHAR(15)  NOT NULL,               -- 'OBAT', 'ENG', 'WH'
    `nama_gudang`            VARCHAR(80)  NOT NULL,               -- 'Gudang Obat', 'Gudang Engineering', 'Gudang Warehouse'
    `suffix_dokumen`         VARCHAR(10)  NOT NULL,               -- 'OBT', 'ENG', 'WH'
    `adapter_key`            VARCHAR(30)  NOT NULL DEFAULT 'STD', -- 'GUDANG_OBAT', 'GUDANG_ENG', 'GUDANG_WH'
    `db_name`                VARCHAR(64)  NOT NULL,               -- 'gudang', 'gudang', 'warehouse'
    `db_host`                VARCHAR(64)  NOT NULL DEFAULT '192.104.30.224',
    `db_port`                INT          NOT NULL DEFAULT 3306,
    `accurate_branch_code`   VARCHAR(30)  NULL DEFAULT NULL,      -- OBAT: '2125890400'
    `accurate_warehouse_id`  VARCHAR(50)  NULL DEFAULT NULL,      -- OBAT: 'OBAT'
    `accurate_ap_account`    VARCHAR(30)  NULL DEFAULT NULL,      -- OBAT: '210102'
    `accurate_terms_id`      VARCHAR(30)  NULL DEFAULT 'C.O.D',
    `accurate_default_vend`  VARCHAR(50)  NULL DEFAULT NULL,      -- OBAT: 'S-200241IDR'
    `wajib_konversi_kemasan` TINYINT(1)   NOT NULL DEFAULT 1,     -- 1=OBAT/WH, 0=ENG
    `wajib_harga_di_op`      TINYINT(1)   NOT NULL DEFAULT 0,     -- 0=Opsional (Qty saja boleh), 1=Wajib isi harga
    `aktif`                  TINYINT(1)   NOT NULL DEFAULT 1,
    `updated_at`             DATETIME     NULL DEFAULT NULL,
    PRIMARY KEY (`kode_gudang`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT IGNORE INTO `pur_gudang_config`
(`kode_gudang`, `nama_gudang`, `suffix_dokumen`, `adapter_key`, `db_name`, `db_host`, `db_port`,
 `accurate_branch_code`, `accurate_warehouse_id`, `accurate_ap_account`, `accurate_terms_id`,
 `accurate_default_vend`, `wajib_konversi_kemasan`, `wajib_harga_di_op`, `aktif`)
VALUES
('OBAT', 'Gudang Obat',        'OBT', 'GUDANG_OBAT', 'gudang',    '192.104.30.224', 3306, '2125890400', 'OBAT', '210102', 'C.O.D', 'S-200241IDR', 1, 0, 1),
('ENG',  'Gudang Engineering', 'ENG', 'GUDANG_ENG',  'gudang',    '192.104.30.224', 3306, NULL,         NULL,   NULL,     'C.O.D', NULL,          0, 0, 1),
('WH',   'Gudang Warehouse',   'WH',  'GUDANG_WH',   'warehouse', '192.104.30.224', 3306, NULL,         NULL,   NULL,     'C.O.D', NULL,          1, 0, 0);

-- ----------------------------------------------------------------------------
-- 2. Master Supplier Terpusat & Pemetaan Vendor ACCURATE
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS `pur_supplier` (
    `id_supplier`    INT          NOT NULL AUTO_INCREMENT,
    `kode_supplier`  VARCHAR(30)  NOT NULL,
    `nama_supplier`  VARCHAR(150) NOT NULL,
    `alamat`         TEXT         NULL,
    `telepon`        VARCHAR(50)  NULL,
    `kontak_pic`     VARCHAR(100) NULL,
    `npwp`           VARCHAR(40)  NULL,
    `termin_default` VARCHAR(30)  NULL DEFAULT 'C.O.D',
    `mata_uang`      VARCHAR(10)  NOT NULL DEFAULT 'IDR',
    `keterangan`     TEXT         NULL,
    `aktif`          TINYINT(1)   NOT NULL DEFAULT 1,
    `created_at`     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `updated_at`     DATETIME     NULL DEFAULT NULL,
    PRIMARY KEY (`id_supplier`),
    UNIQUE KEY `uk_kode_supplier` (`kode_supplier`),
    KEY `idx_nama_supplier` (`nama_supplier`),
    KEY `idx_supp_aktif` (`aktif`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `pur_supplier_accurate_map` (
    `id_map`             INT         NOT NULL AUTO_INCREMENT,
    `id_supplier`        INT         NOT NULL,
    `kode_gudang`        VARCHAR(15) NOT NULL,               -- 'OBAT', 'ENG', 'WH'
    `accurate_vendor_id` VARCHAR(50) NOT NULL,               -- mis. 'S-200241IDR'
    `updated_at`         DATETIME    NULL DEFAULT NULL,
    PRIMARY KEY (`id_map`),
    UNIQUE KEY `uk_supp_gudang` (`id_supplier`, `kode_gudang`),
    KEY `idx_map_gudang` (`kode_gudang`),
    CONSTRAINT `fk_map_supp`   FOREIGN KEY (`id_supplier`) REFERENCES `pur_supplier`(`id_supplier`) ON DELETE CASCADE,
    CONSTRAINT `fk_map_gudang` FOREIGN KEY (`kode_gudang`) REFERENCES `pur_gudang_config`(`kode_gudang`) ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ----------------------------------------------------------------------------
-- 3. Pengajuan Pembelian Terpusat (pur_pengajuan & pur_pengajuan_detail)
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS `pur_pengajuan` (
    `no_pengajuan`       VARCHAR(40)  NOT NULL,              -- PP-26L-001-OBT / -ENG / -WH
    `asal_gudang`        VARCHAR(15)  NOT NULL,
    `tanggal_pengajuan`  DATE         NOT NULL,
    `tanggal_dibutuhkan` DATE         NULL DEFAULT NULL,
    `diajukan_oleh`      VARCHAR(80)  NULL DEFAULT NULL,
    `departemen_pemohon` VARCHAR(80)  NULL DEFAULT NULL,
    `prioritas`          ENUM('NORMAL','URGENT') NOT NULL DEFAULT 'NORMAL',
    `status`             ENUM('DIAJUKAN','DIREVIEW','DIPESAN','PARSIAL','SELESAI','DIBATALKAN') NOT NULL DEFAULT 'DIAJUKAN',
    `catatan`            TEXT         NULL,
    `created_at`         DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `updated_at`         DATETIME     NULL DEFAULT NULL,
    PRIMARY KEY (`no_pengajuan`),
    KEY `idx_pp_gudang_status` (`asal_gudang`, `status`),
    KEY `idx_pp_tanggal` (`tanggal_pengajuan`),
    CONSTRAINT `fk_pp_gudang` FOREIGN KEY (`asal_gudang`) REFERENCES `pur_gudang_config`(`kode_gudang`) ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `pur_pengajuan_detail` (
    `id_pp_detail`        INT           NOT NULL AUTO_INCREMENT,
    `no_pengajuan`        VARCHAR(40)   NOT NULL,
    `id_barang_gudang`    INT           NULL DEFAULT NULL,   -- OBAT: go_master_obat.id_obat; ENG: NULL (PK pakai kode_barang)
    `kode_barang`         VARCHAR(60)   NOT NULL,
    `nama_barang`         VARCHAR(180)  NOT NULL,
    `spesifikasi_teknis`  VARCHAR(255)  NULL DEFAULT NULL,   -- Merk / Part No / Ukuran (ENG & WH)
    `mesin_atau_bagian`   VARCHAR(100)  NULL DEFAULT NULL,
    `qty_input`           DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    `satuan_input`        VARCHAR(30)   NOT NULL,
    `konversi_ke_dasar`   DECIMAL(12,4) NOT NULL DEFAULT 1.0000,
    `qty_diminta`         DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    `satuan_dasar`        VARCHAR(30)   NOT NULL,
    `qty_dipesan`         DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    `qty_diterima`        DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    `stok_saat_ajukan`    DECIMAL(12,2) NULL DEFAULT NULL,
    `tgl_datang_terakhir` DATE          NULL DEFAULT NULL,
    `keterangan`          VARCHAR(255)  NULL DEFAULT NULL,
    PRIMARY KEY (`id_pp_detail`),
    KEY `idx_ppd_no` (`no_pengajuan`),
    KEY `idx_ppd_kode` (`kode_barang`),
    CONSTRAINT `fk_ppd_header` FOREIGN KEY (`no_pengajuan`) REFERENCES `pur_pengajuan`(`no_pengajuan`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ----------------------------------------------------------------------------
-- 4. Order Pembelian / OP Terpisah (pur_op & pur_op_detail)
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS `pur_op` (
    `no_op`           VARCHAR(40)   NOT NULL,
    `no_antrian`      VARCHAR(30)   NULL DEFAULT NULL,       -- Opsional (YYMMNNN atau manual)
    `asal_gudang`     VARCHAR(15)   NOT NULL,                -- 'OBAT', 'ENG', 'WH', atau 'MULTI'
    `tanggal_op`      DATE          NOT NULL,
    `estimasi_datang` DATE          NULL DEFAULT NULL,
    `id_supplier`     INT           NULL DEFAULT NULL,
    `nama_supplier`   VARCHAR(150)  NOT NULL,                -- Snapshot nama supplier
    `mata_uang`       VARCHAR(10)   NOT NULL DEFAULT 'IDR',
    `termin`          VARCHAR(30)   NULL DEFAULT 'C.O.D',
    `status`          ENUM('DIPESAN','PARSIAL','SELESAI','DIBATALKAN') NOT NULL DEFAULT 'DIPESAN',
    `dibuat_oleh`     VARCHAR(80)   NULL DEFAULT NULL,
    `keterangan`      TEXT          NULL,
    `created_at`      DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `updated_at`      DATETIME      NULL DEFAULT NULL,
    PRIMARY KEY (`no_op`),
    KEY `idx_op_antrian` (`no_antrian`),
    KEY `idx_op_gudang_status` (`asal_gudang`, `status`),
    KEY `idx_op_tanggal` (`tanggal_op`),
    KEY `idx_op_supp` (`id_supplier`),
    CONSTRAINT `fk_op_supp` FOREIGN KEY (`id_supplier`) REFERENCES `pur_supplier`(`id_supplier`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `pur_op_detail` (
    `id_op_detail`       INT           NOT NULL AUTO_INCREMENT,
    `no_op`              VARCHAR(40)   NOT NULL,
    `id_pp_detail`       INT           NULL DEFAULT NULL,    -- NULL jika OP langsung tanpa PP
    `asal_gudang`        VARCHAR(15)   NOT NULL,
    `id_barang_gudang`   INT           NULL DEFAULT NULL,
    `kode_barang`        VARCHAR(60)   NOT NULL,
    `nama_barang`        VARCHAR(180)  NOT NULL,
    `qty_order_input`    DECIMAL(12,2) NOT NULL,
    `satuan_input`       VARCHAR(30)   NOT NULL,
    `konversi_ke_dasar`  DECIMAL(12,4) NOT NULL DEFAULT 1.0000,
    `qty_order_dasar`    DECIMAL(12,2) NOT NULL,
    `satuan_dasar`       VARCHAR(30)   NOT NULL,
    `qty_diterima_dasar` DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    `harga_satuan`       DECIMAL(15,2) NOT NULL DEFAULT 0.00, -- Opsional (0 jika qty saja)
    `diskon_persen`      DECIMAL(5,2)  NOT NULL DEFAULT 0.00,
    `keterangan`         VARCHAR(255)  NULL DEFAULT NULL,
    PRIMARY KEY (`id_op_detail`),
    KEY `idx_opd_no` (`no_op`),
    KEY `idx_opd_ppd` (`id_pp_detail`),
    KEY `idx_opd_gudang` (`asal_gudang`),
    CONSTRAINT `fk_opd_header` FOREIGN KEY (`no_op`)       REFERENCES `pur_op`(`no_op`) ON DELETE CASCADE,
    CONSTRAINT `fk_opd_ppd`    FOREIGN KEY (`id_pp_detail`) REFERENCES `pur_pengajuan_detail`(`id_pp_detail`) ON DELETE SET NULL,
    CONSTRAINT `fk_opd_gudang` FOREIGN KEY (`asal_gudang`)  REFERENCES `pur_gudang_config`(`kode_gudang`) ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ----------------------------------------------------------------------------
-- 5. Bukti Terima Barang Terpusat (pur_btb & pur_btb_detail)
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS `pur_btb` (
    `no_btb`               VARCHAR(40)  NOT NULL,            -- BTB-26L-001-OBT / -ENG / -WH
    `asal_gudang`          VARCHAR(15)  NOT NULL,
    `tanggal_btb`          DATE         NOT NULL,
    `no_op`                VARCHAR(40)  NULL DEFAULT NULL,
    `no_pengajuan`         VARCHAR(40)  NULL DEFAULT NULL,
    `id_supplier`          INT          NULL DEFAULT NULL,
    `nama_supplier`        VARCHAR(150) NOT NULL,
    `no_surat_jalan`       VARCHAR(80)  NULL DEFAULT NULL,
    `gudang_tujuan_label`  VARCHAR(60)  NULL DEFAULT NULL,
    `diterima_oleh`        VARCHAR(80)  NULL DEFAULT NULL,
    `status_sync_gudang`   ENUM('PENDING','SYNCED','FAILED') NOT NULL DEFAULT 'PENDING',
    `exported_accurate_at` DATETIME     NULL DEFAULT NULL,
    `keterangan`           TEXT         NULL,
    `created_at`           DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (`no_btb`),
    KEY `idx_btb_gudang_tgl` (`asal_gudang`, `tanggal_btb`),
    KEY `idx_btb_op` (`no_op`),
    KEY `idx_btb_export` (`asal_gudang`, `exported_accurate_at`),
    KEY `idx_btb_sync` (`status_sync_gudang`),
    CONSTRAINT `fk_btb_gudang` FOREIGN KEY (`asal_gudang`) REFERENCES `pur_gudang_config`(`kode_gudang`) ON UPDATE CASCADE,
    CONSTRAINT `fk_btb_op`     FOREIGN KEY (`no_op`)       REFERENCES `pur_op`(`no_op`) ON DELETE SET NULL,
    CONSTRAINT `fk_btb_supp`   FOREIGN KEY (`id_supplier`) REFERENCES `pur_supplier`(`id_supplier`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `pur_btb_detail` (
    `id_btb_detail`     INT           NOT NULL AUTO_INCREMENT,
    `no_btb`            VARCHAR(40)   NOT NULL,
    `id_op_detail`      INT           NULL DEFAULT NULL,
    `id_pp_detail`      INT           NULL DEFAULT NULL,
    `id_barang_gudang`  INT           NULL DEFAULT NULL,
    `kode_barang`       VARCHAR(60)   NOT NULL,
    `nama_barang`       VARCHAR(180)  NOT NULL,
    `kode_rak_tujuan`   VARCHAR(30)   NULL DEFAULT NULL,
    `qty_input`         DECIMAL(12,2) NOT NULL,
    `satuan_input`      VARCHAR(30)   NOT NULL,
    `konversi_ke_dasar` DECIMAL(12,4) NOT NULL DEFAULT 1.0000,
    `qty_masuk_dasar`   DECIMAL(12,2) NOT NULL,
    `satuan_dasar`      VARCHAR(30)   NOT NULL,
    `harga_satuan`      DECIMAL(15,2) NOT NULL DEFAULT 0.00,
    `no_batch_atau_sn`  VARCHAR(80)   NULL DEFAULT NULL,
    `tgl_expired`       DATE          NULL DEFAULT NULL,
    `keterangan`        VARCHAR(255)  NULL DEFAULT NULL,
    PRIMARY KEY (`id_btb_detail`),
    KEY `idx_btbd_no` (`no_btb`),
    KEY `idx_btbd_opd` (`id_op_detail`),
    KEY `idx_btbd_ppd` (`id_pp_detail`),
    CONSTRAINT `fk_btbd_header` FOREIGN KEY (`no_btb`)       REFERENCES `pur_btb`(`no_btb`) ON DELETE CASCADE,
    CONSTRAINT `fk_btbd_opd`    FOREIGN KEY (`id_op_detail`) REFERENCES `pur_op_detail`(`id_op_detail`) ON DELETE SET NULL,
    CONSTRAINT `fk_btbd_ppd`    FOREIGN KEY (`id_pp_detail`) REFERENCES `pur_pengajuan_detail`(`id_pp_detail`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ----------------------------------------------------------------------------
-- 6. Retur Pembelian, User & Hak Akses, Audit Log
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS `pur_retur_pembelian` (
    `no_retur`      VARCHAR(40)  NOT NULL,                   -- RTR-26L-001-OBT / -ENG / -WH
    `no_btb`        VARCHAR(40)  NOT NULL,
    `asal_gudang`   VARCHAR(15)  NOT NULL,
    `tanggal_retur` DATE         NOT NULL,
    `id_supplier`   INT          NULL DEFAULT NULL,
    `nama_supplier` VARCHAR(150) NOT NULL,
    `alasan_retur`  TEXT         NOT NULL,
    `buka_sisa_op`  TINYINT(1)   NOT NULL DEFAULT 1,
    `dibuat_oleh`   VARCHAR(80)  NULL DEFAULT NULL,
    `created_at`    DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (`no_retur`),
    KEY `idx_rtr_btb` (`no_btb`),
    KEY `idx_rtr_gudang` (`asal_gudang`),
    CONSTRAINT `fk_rtr_btb`    FOREIGN KEY (`no_btb`)      REFERENCES `pur_btb`(`no_btb`),
    CONSTRAINT `fk_rtr_gudang` FOREIGN KEY (`asal_gudang`) REFERENCES `pur_gudang_config`(`kode_gudang`) ON UPDATE CASCADE,
    CONSTRAINT `fk_rtr_supp`   FOREIGN KEY (`id_supplier`) REFERENCES `pur_supplier`(`id_supplier`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `pur_retur_pembelian_detail` (
    `id_retur_detail`  INT           NOT NULL AUTO_INCREMENT,
    `no_retur`         VARCHAR(40)   NOT NULL,
    `id_btb_detail`    INT           NULL DEFAULT NULL,
    `id_barang_gudang` INT           NULL DEFAULT NULL,
    `kode_barang`      VARCHAR(60)   NOT NULL,
    `nama_barang`      VARCHAR(180)  NOT NULL,
    `qty_retur_dasar`  DECIMAL(12,2) NOT NULL,
    `satuan_dasar`     VARCHAR(30)   NOT NULL,
    `kondisi_barang`   VARCHAR(100)  NULL DEFAULT NULL,      -- 'CACAT', 'SALAH KIRIM', 'EXPIRED'
    PRIMARY KEY (`id_retur_detail`),
    KEY `idx_rtrd_no` (`no_retur`),
    KEY `idx_rtrd_btbd` (`id_btb_detail`),
    CONSTRAINT `fk_rtrd_header` FOREIGN KEY (`no_retur`)      REFERENCES `pur_retur_pembelian`(`no_retur`) ON DELETE CASCADE,
    CONSTRAINT `fk_rtrd_btbd`   FOREIGN KEY (`id_btb_detail`) REFERENCES `pur_btb_detail`(`id_btb_detail`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `pur_user` (
    `id_user`       INT          NOT NULL AUTO_INCREMENT,
    `username`      VARCHAR(50)  NOT NULL,
    `password_hash` VARCHAR(200) NOT NULL,
    `nama_lengkap`  VARCHAR(100) NOT NULL,
    `role`          ENUM('SUPERADMIN','SUPERVISOR','PURCHASING','PENERIMAAN','VIEWER') NOT NULL DEFAULT 'PURCHASING',
    `akses_gudang`  VARCHAR(50)  NOT NULL DEFAULT 'ALL',     -- 'ALL' atau kombinasi 'OBAT,ENG,WH'
    `aktif`         TINYINT(1)   NOT NULL DEFAULT 1,
    `created_at`    DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `updated_at`    DATETIME     NULL DEFAULT NULL,
    PRIMARY KEY (`id_user`),
    UNIQUE KEY `uk_pur_username` (`username`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `pur_audit_log` (
    `id_log`      BIGINT      NOT NULL AUTO_INCREMENT,
    `waktu`       DATETIME    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `username`    VARCHAR(50) NOT NULL,
    `aksi`        VARCHAR(50) NOT NULL,                      -- 'LOGIN', 'SIMPAN_SUPPLIER', 'BUAT_OP', 'SIMPAN_BTB', 'EXPORT_XML', dll.
    `asal_gudang` VARCHAR(15) NULL DEFAULT NULL,
    `no_dokumen`  VARCHAR(40) NULL DEFAULT NULL,
    `ringkasan`   TEXT        NULL,
    PRIMARY KEY (`id_log`),
    KEY `idx_audit_dok` (`no_dokumen`),
    KEY `idx_audit_waktu` (`waktu`),
    KEY `idx_audit_aksi` (`aksi`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
