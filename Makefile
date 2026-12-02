SHELL := /bin/bash
GREEN  := \033[32m
CYAN   := \033[36m
RESET  := \033[0m

STAGES = pre build tests sec package publish

.PHONY: all $(STAGES)

all: $(STAGES)
	@echo -e "$(GREEN)✔ PIPELINE COMPLETE$(RESET)"

pre:
	@echo -e "$(CYAN)STAGE 1$(RESET) Pre-checks"
	@dotnet restore

build:
	@echo -e "$(CYAN)STAGE 2$(RESET) Build"
	@dotnet build -c Release

tests:
	@echo -e "$(CYAN)STAGE 3$(RESET) Tests"
	@dotnet test tests/FolderCompass.Tests/FolderCompass.Tests.csproj --no-build -c Release

sec:
	@echo -e "$(CYAN)STAGE 4$(RESET) Security"

package:
	@echo -e "$(CYAN)STAGE 5$(RESET) Package"
	@dotnet publish src/FolderCompass.App/FolderCompass.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o publish/

publish:
	@echo -e "$(CYAN)STAGE 6$(RESET) Publish"