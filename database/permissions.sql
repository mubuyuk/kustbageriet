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