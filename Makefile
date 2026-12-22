.DEFAULT_GOAL := help
SHELL := /bin/sh
.SHELLFLAGS := -eu -c

DOTNET ?= dotnet
PYTHON ?= python3
COMPOSE ?= docker compose
CONFIGURATION ?= Debug
API_URL ?= $(DVLD_TEST_API_URL)

SOLUTION := backend/DVLD.sln
API_PROJECT := backend/DVLD.API/DVLD.API.csproj
UNIT_TEST_PROJECT := backend/tests/DVLD.Business.Tests/DVLD.Business.Tests.csproj
API_TEST_PROJECT := backend/tests/DVLD.API.Tests/DVLD.API.Tests.csproj
INTEGRATION_TEST_PROJECT := backend/tests/DVLD.Data.IntegrationTests/DVLD.Data.IntegrationTests.csproj
DB_UPDATES := database/init/02-person-national-number-index.sql \
	database/init/03-user-person-index.sql \
	database/init/04-refresh-tokens.sql \
	database/init/05-application-types.sql \
	database/init/06-license-classes.sql \
	database/init/07-license-constraints.sql \
	database/init/08-remaining-controller-features.sql \
	database/init/09-missing-dvld-features.sql

.PHONY: help restore build run watch test test-unit test-integration test-api clean \
	docker-build docker-up docker-down docker-logs docker-ps db-up db-shell db-update jwt-key

help: ## Show available commands (default)
	@awk 'BEGIN { FS = ":.*## "; printf "Usage: make <target> [CONFIGURATION=Release]\n\n" } /^[a-zA-Z0-9_-]+:.*## / { printf "  %-20s %s\n", $$1, $$2 }' $(MAKEFILE_LIST)

restore: ## Restore .NET dependencies
	$(DOTNET) restore $(SOLUTION)

build: ## Build the backend solution
	$(DOTNET) build $(SOLUTION) --configuration $(CONFIGURATION)

run: ## Run the local API at http://localhost:5185/swagger
	$(DOTNET) run --project $(API_PROJECT) --configuration $(CONFIGURATION) --launch-profile http

watch: ## Run the local API with automatic reload
	$(DOTNET) watch --project $(API_PROJECT) run --configuration $(CONFIGURATION) --launch-profile http

test: ## Run all .NET tests (Docker required for integration tests)
	$(DOTNET) test $(SOLUTION) --configuration $(CONFIGURATION)

test-unit: ## Run business and controller tests without Docker
	$(DOTNET) test $(UNIT_TEST_PROJECT) --configuration $(CONFIGURATION)
	$(DOTNET) test $(API_TEST_PROJECT) --configuration $(CONFIGURATION)

test-integration: ## Run repository tests against disposable PostgreSQL containers
	$(DOTNET) test $(INTEGRATION_TEST_PROJECT) --configuration $(CONFIGURATION)

test-api: ## Run HTTP tests: make test-api API_URL=http://localhost:5185
	@test -n "$(API_URL)" || { printf '%s\n' 'Set API_URL to a disposable running API, e.g. make test-api API_URL=http://localhost:5185' >&2; exit 1; }
	DVLD_TEST_API_URL="$(API_URL)" $(PYTHON) -m unittest discover -s backend/tests -p 'test_*_api.py' -v

clean: ## Clean .NET build outputs
	$(DOTNET) clean $(SOLUTION) --configuration $(CONFIGURATION)

docker-build: ## Build the backend Docker image
	$(COMPOSE) build backend

docker-up: ## Build and start the backend and database
	$(COMPOSE) up -d --build --wait

docker-down: ## Stop Docker services and keep database data
	$(COMPOSE) down

docker-logs: ## Follow backend and database logs
	$(COMPOSE) logs -f backend database

docker-ps: ## Show Docker service status
	$(COMPOSE) ps

db-up: ## Start PostgreSQL and wait until it is healthy
	$(COMPOSE) up -d --wait database

db-shell: ## Open psql in the running database container
	$(COMPOSE) exec database sh -c 'exec psql -U "$$POSTGRES_USER" -d "$$POSTGRES_DB"'

db-update: ## Apply scripts 02-09 to an existing running database
	@for sql_file in $(DB_UPDATES); do \
		printf 'Applying %s\n' "$$sql_file"; \
		$(COMPOSE) exec -T database sh -c 'exec psql -U "$$POSTGRES_USER" -d "$$POSTGRES_DB" -v ON_ERROR_STOP=1' < "$$sql_file"; \
	done

jwt-key: ## Generate a signing key to save as JWT_SIGNING_KEY in .env
	@openssl rand -base64 48
