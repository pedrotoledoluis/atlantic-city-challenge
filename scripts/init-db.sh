#!/bin/bash
# Wait for SQL Server to be ready
echo "Waiting for SQL Server (ac-sqlserver) to start..."
for i in {1..60}; do
    # Note: Using ac-sqlserver as the host because they are in the same docker network
    /opt/mssql-tools18/bin/sqlcmd -S ac-sqlserver -U sa -P $MSSQL_SA_PASSWORD -C -Q "SELECT 1" &> /dev/null
    if [ $? -eq 0 ]; then
        echo "SQL Server is up!"
        break
    fi
    echo "Retrying (attempt $i)..."
    sleep 2
done

# Run the setup script to create the DB and the schema
echo "Running database setup..."
/opt/mssql-tools18/bin/sqlcmd -S ac-sqlserver -U sa -P $MSSQL_SA_PASSWORD -C -i /scripts/database.sql
echo "Database setup completed!"
