-- Create database
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'auth_db')
BEGIN
    CREATE DATABASE auth_db;
END
GO

USE auth_db;
GO

-- Create Logs table
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Logs]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Logs] (
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [Fecha] [datetime] NULL,
        [Nivel] [nvarchar](50) NULL,
        [Mensaje] [nvarchar](max) NULL,
        [Usuario] [nvarchar](100) NULL,
        [Excepcion] [nvarchar](max) NULL,
        PRIMARY KEY CLUSTERED ([Id] ASC)
        WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF,
              ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
        ON [PRIMARY]
    ) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY];
END
GO

-- Create Usuario table
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Usuario]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Usuario] (
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [Email] [nvarchar](100) NOT NULL,
        [Password] [nvarchar](100) NOT NULL,
        [Nombre] [nvarchar](100) NOT NULL,
        [Rol] [nvarchar](50) NOT NULL,
        [Departamento] [nvarchar](100) NOT NULL,
        [GoogleAuthKey] [nvarchar](100) NULL,
        [IsGoogleAuthEnabled] [bit] NULL,
        [TwoFactorEnabled] [bit] NULL,
        [FechaCreacion] [datetime] NULL,
        PRIMARY KEY CLUSTERED ([Id] ASC)
        WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF,
              ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
        ON [PRIMARY]
    ) ON [PRIMARY];
END
GO

-- Insert initial data only if table is empty
IF NOT EXISTS (SELECT * FROM [dbo].[Usuario])
BEGIN
    INSERT INTO Usuario ([Email], [Password], [Nombre], [Rol], [Departamento], [GoogleAuthKey], [IsGoogleAuthEnabled], [TwoFactorEnabled], [FechaCreacion])
    VALUES ('admin@empresa.com', 'admin123', 'Administrador Principal', 'Administrador', 'TI', NULL, 0, 0, GETDATE());

    INSERT INTO Usuario ([Email], [Password], [Nombre], [Rol], [Departamento], [GoogleAuthKey], [IsGoogleAuthEnabled], [TwoFactorEnabled], [FechaCreacion])
    VALUES ('usuario1@empresa.com', 'user123', 'Juan Pérez', 'Usuario', 'Ventas', NULL, 0, 0, GETDATE());

    INSERT INTO Usuario ([Email], [Password], [Nombre], [Rol], [Departamento], [GoogleAuthKey], [IsGoogleAuthEnabled], [TwoFactorEnabled], [FechaCreacion])
    VALUES ('usuario2@empresa.com', 'user456', 'María López', 'Supervisor', 'Recursos Humanos', NULL, 1, 1, GETDATE());

    INSERT INTO Usuario ([Email], [Password], [Nombre], [Rol], [Departamento], [GoogleAuthKey], [IsGoogleAuthEnabled], [TwoFactorEnabled], [FechaCreacion])
    VALUES ('gerente@empresa.com', 'gerente123', 'Carlos García', 'Gerente', 'Operaciones', NULL, 0, 0, GETDATE());

    INSERT INTO Usuario ([Email], [Password], [Nombre], [Rol], [Departamento], [GoogleAuthKey], [IsGoogleAuthEnabled], [TwoFactorEnabled], [FechaCreacion])
    VALUES ('antonio.anampa@gmail.com', 'admin123', 'Administrador Principal', 'Administrador', 'TI', 'JA7IPJELZGF5PTJ6IXJDRRKYHKKKGUBX', 1, 1, GETDATE());
END
GO

PRINT 'Database auth_db initialized successfully!';
GO
