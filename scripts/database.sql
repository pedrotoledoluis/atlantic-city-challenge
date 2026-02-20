-- Database Schema for Atlantic City Challenge
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'AtlanticCityDB')
BEGIN
    CREATE DATABASE AtlanticCityDB;
END
GO

USE AtlanticCityDB;
GO

-- Tracking of Excel uploads
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'CargaArchivo')
BEGIN
    CREATE TABLE CargaArchivo (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        NombreArchivo VARCHAR(200) NOT NULL,
        Usuario VARCHAR(150) NOT NULL,
        FechaRegistro DATETIME DEFAULT GETDATE(),
        Estado VARCHAR(50) NOT NULL, -- Pendiente, En proceso, Cargado, Finalizado, Notificado, Rechazado
        FechaFin DATETIME NULL,
        RutaSeaweed VARCHAR(500) NULL
    );
END

-- Processed data from Excel
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'DataProcesada')
BEGIN
    CREATE TABLE DataProcesada (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        IdCarga INT NOT NULL,
        Periodo VARCHAR(10) NOT NULL, -- YYYY-MM
        CodigoProducto VARCHAR(100) NOT NULL,
        NombreProducto VARCHAR(200) NULL,
        Precio DECIMAL(18,2) NULL,
        Stock INT NULL,
        FOREIGN KEY (IdCarga) REFERENCES CargaArchivo(Id)
    );
END

-- Audit/Logs for failures
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AuditoriaTrazabilidad')
BEGIN
    CREATE TABLE AuditoriaTrazabilidad (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        IdCarga INT NOT NULL,
        TipoError VARCHAR(100) NOT NULL, -- DuplicadoPeriodo, DuplicadoProducto, FormatoInvalido, etc.
        Detalle NVARCHAR(MAX) NOT NULL,
        FechaRegistro DATETIME DEFAULT GETDATE(),
        FOREIGN KEY (IdCarga) REFERENCES CargaArchivo(Id)
    );
END
GO
