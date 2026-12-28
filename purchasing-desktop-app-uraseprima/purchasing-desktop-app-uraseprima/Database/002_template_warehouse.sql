-- ============================================================================
-- Template Kontrak Database Gudang Warehouse (WH) - PT. Urase Prima
-- Kompatibel: MariaDB 10.1.38 (InnoDB, utf8mb4_unicode_ci)
-- Jalankan skrip ini saat aplikasi Gudang Warehouse siap diaktifkan.
-- Setelah dijalankan, cukup aktifkan kode gudang 'WH' di menu Gudang.
-- ============================================================================

CREATE DATABASE IF NOT EXISTS `warehouse`
  DEFAULT CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE `warehouse`;

CREATE TABLE IF NOT EXISTS `wh_master_rak` (
    `id_rak`      INT          NOT NULL AUTO_INCREMENT,
    `kode_rak`    VARCHAR(30)  NOT NULL,
    `keterangan`  VARCHAR(255) NULL DEFAULT NULL,
    `created_at`  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (`id_rak`),
    UNIQUE KEY `uk_wh_kode_rak` (`kode_rak`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `wh_master_barang` (
    `id_barang`       INT           NOT NULL AUTO_INCREMENT,
    `kode_barang`     VARCHAR(60)   NOT NULL,
    `nama_barang`     VARCHAR(180)  NOT NULL,
    `kategori`        VARCHAR(80)   NULL DEFAULT NULL,
    `satuan`          VARCHAR(30)   NOT NULL DEFAULT 'PCS',
    `jenis_kemasan`   VARCHAR(50)   NULL DEFAULT NULL,
    `qty_per_kemasan` DECIMAL(12,2) NOT NULL DEFAULT 1.00,
    `min_stock`       DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    `stok_saat_ini`   DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    `kode_rak`        VARCHAR(30)   NULL DEFAULT NULL,
    `barcode`         VARCHAR(100)  NULL DEFAULT NULL,
    `keterangan`      VARCHAR(255)  NULL DEFAULT NULL,
    `created_at`      DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (`id_barang`),
    UNIQUE KEY `uk_wh_kode_barang` (`kode_barang`),
    UNIQUE KEY `uk_wh_barcode` (`barcode`),
    KEY `idx_wh_rak` (`kode_rak`),
    CONSTRAINT `fk_wh_barang_rak` FOREIGN KEY (`kode_rak`) REFERENCES `wh_master_rak`(`kode_rak`) ON DELETE SET NULL ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `wh_mutasi_stok` (
    `id_mutasi`    INT            NOT NULL AUTO_INCREMENT,
    `id_barang`    INT            NOT NULL,
    `no_referensi` VARCHAR(50)    NULL DEFAULT NULL,
    `tanggal`      DATE           NOT NULL,
    `jenis_mutasi` ENUM('IN','OUT') NOT NULL,
    `qty`          DECIMAL(12,2)  NOT NULL,
    `keterangan`   VARCHAR(255)   NULL DEFAULT NULL,
    `created_at`   DATETIME       NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (`id_mutasi`),
    KEY `idx_wh_mut_barang` (`id_barang`),
    KEY `idx_wh_mut_ref` (`no_referensi`),
    CONSTRAINT `fk_wh_mut_barang` FOREIGN KEY (`id_barang`) REFERENCES `wh_master_barang`(`id_barang`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `wh_barang_keluar` (
    `no_bkb`      VARCHAR(50)  NOT NULL,
    `tanggal`     DATE         NOT NULL,
    `bagian`      VARCHAR(100) NOT NULL,
    `penerima`    VARCHAR(150) NULL DEFAULT NULL,
    `referensi`   VARCHAR(100) NULL DEFAULT NULL,
    `keterangan`  VARCHAR(255) NULL DEFAULT NULL,
    `created_at`  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (`no_bkb`),
    KEY `idx_wh_bkb_tgl` (`tanggal`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `wh_riwayat_barang_keluar` (
    `id_riwayat`  INT           NOT NULL AUTO_INCREMENT,
    `no_bkb`      VARCHAR(50)   NOT NULL,
    `kode_barang` VARCHAR(60)   NOT NULL,
    `nama_barang` VARCHAR(180)  NOT NULL,
    `jumlah`      DECIMAL(12,2) NOT NULL,
    `satuan`      VARCHAR(30)   NULL DEFAULT NULL,
    `kode_rak`    VARCHAR(30)   NULL DEFAULT NULL,
    `keterangan`  VARCHAR(255)  NULL DEFAULT NULL,
    PRIMARY KEY (`id_riwayat`),
    KEY `idx_wh_bkb_det` (`no_bkb`),
    CONSTRAINT `fk_wh_bkb_det` FOREIGN KEY (`no_bkb`) REFERENCES `wh_barang_keluar`(`no_bkb`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
