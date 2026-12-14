-- Web App Managed Identity
CREATE USER [app-kustbageriet-dev]
FROM EXTERNAL PROVIDER;

-- Least Privilege permissions
GRANT SELECT ON dbo.Products TO [app-kustbageriet-dev];
GRANT INSERT ON dbo.Orders TO [app-kustbageriet-dev];
GRANT INSERT ON dbo.OrderItems TO [app-kustbageriet-dev];

-- Required by EF Core to retrieve generated IDs
GRANT SELECT ON OBJECT::dbo.OrderItems (Id)
TO [app-kustbageriet-dev];

-- Function App Managed Identity
CREATE USER [func-kustbageriet-dev]
FROM EXTERNAL PROVIDER;

-- Least Privilege permissions for production reports
GRANT SELECT ON dbo.Products TO [func-kustbageriet-dev];
GRANT SELECT ON dbo.Orders TO [func-kustbageriet-dev];
GRANT SELECT ON dbo.OrderItems TO [func-kustbageriet-dev];
