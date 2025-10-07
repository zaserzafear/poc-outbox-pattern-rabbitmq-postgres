dotnet ef migrations add Initial --project Unjai.Infrastructure/Unjai.Infrastructure.csproj --startup-project Unjai.Api/Unjai.Api.csproj --context AppDbContext

dotnet ef migrations remove --project Unjai.Infrastructure/Unjai.Infrastructure.csproj --startup-project Unjai.Api/Unjai.Api.csproj --context AppDbContext

dotnet ef migrations script --project Unjai.Infrastructure/Unjai.Infrastructure.csproj --startup-project Unjai.Api/Unjai.Api.csproj --context AppDbContext \
    -o script.sql


docker exec -it kafka1 kafka-topics \
    --create \
    --topic outbox-messages \
    --bootstrap-server kafka1:9092 \
    --replication-factor 3 \
    --partitions 3