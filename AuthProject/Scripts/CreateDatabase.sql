-- Crear base de datos
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'AuthDB')
BEGIN
    CREATE DATABASE AuthDB;
END
GO

USE AuthDB;
GO

-- Crear tabla Usuario
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Usuario' and xtype='U')
BEGIN
    CREATE TABLE Usuario (
        Id INT PRIMARY KEY IDENTITY(1,1),
        Email NVARCHAR(100) UNIQUE NOT NULL,
        Password NVARCHAR(100) NOT NULL,
        Nombre NVARCHAR(100) NOT NULL,
        Rol NVARCHAR(50) NOT NULL,
        Departamento NVARCHAR(100) NOT NULL,
        GoogleAuthKey NVARCHAR(100) NULL,
        IsGoogleAuthEnabled BIT DEFAULT 0,
        TwoFactorEnabled BIT DEFAULT 0,
        FechaCreacion DATETIME DEFAULT GETDATE()
    );
END
GO

-- Insertar datos de ejemplo si no existen
IF NOT EXISTS (SELECT 1 FROM Usuario WHERE Email = 'admin@empresa.com')
BEGIN
    INSERT INTO Usuario (Email, Password, Nombre, Rol, Departamento, GoogleAuthKey, IsGoogleAuthEnabled, TwoFactorEnabled)
    VALUES 
    ('admin@empresa.com', 'admin123', 'Administrador Principal', 'Administrador', 'TI', NULL, 0, 0),
    ('usuario1@empresa.com', 'user123', 'Juan Pérez', 'Usuario', 'Ventas', NULL, 0, 0),
    ('usuario2@empresa.com', 'user456', 'María López', 'Supervisor', 'Recursos Humanos', NULL, 1, 1),
    ('gerente@empresa.com', 'gerente123', 'Carlos García', 'Gerente', 'Operaciones', NULL, 0, 0);
END
GO

-- Crear tabla para logs (opcional)
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Logs' and xtype='U')
BEGIN
    CREATE TABLE Logs (
        Id INT PRIMARY KEY IDENTITY(1,1),
        Fecha DATETIME DEFAULT GETDATE(),
        Nivel NVARCHAR(50),
        Mensaje NVARCHAR(MAX),
        Usuario NVARCHAR(100),
        Excepcion NVARCHAR(MAX)
    );
END
GO