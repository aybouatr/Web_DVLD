.DEFAULT_GOAL := help

DOTNET ?= dotnet
COMPOSE ?= docker compose
CONFIGURATION ?= Debug

SOLUTION := backend/DVLD.sln
API_PROJECT := backend/DVLD.API/DVLD.API.csproj

.PHONY: help run down clean fclean

help:
	@printf '%s\n' \
		'run       Start the API locally' \
		'down      Stop Docker services and keep database data' \
		'clean     Clean .NET build outputs' \
		'fclean    Clean .NET outputs and delete Docker volumes and database data'

run:
	$(DOTNET) run --project $(API_PROJECT) --configuration $(CONFIGURATION) --launch-profile http

down:
	$(COMPOSE) down

clean:
	$(DOTNET) clean $(SOLUTION) --configuration $(CONFIGURATION)

fclean: clean
	$(COMPOSE) down --volumes
