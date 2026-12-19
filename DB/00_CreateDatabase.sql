-- 建立資料庫，手動建置時才需要（網站的「資料庫設定」會自己建立）

IF DB_ID(N'LikeListDB') IS NULL
    CREATE DATABASE LikeListDB;
GO
