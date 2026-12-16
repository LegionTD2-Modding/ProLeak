SHELL := /bin/bash
.DEFAULT_GOAL := help

-include local.mk

VERSION ?= 0.0.0
GAME ?=
PLUGINS ?=
CONFIG ?=
UPDATES ?= $(or $(XDG_CACHE_HOME),$(HOME)/.cache)/proleak/updates
MAPS ?=
RULES ?=
BEFORE ?=
STEPS ?=
RULES_COMMAND ?=
EXTRA_TESTS ?=
MSIX_RELEASE ?=
PWSH ?= $(shell command -v pwsh 2>/dev/null)
SERVER_DIR ?= $(abspath $(or $(ProLeakServerDir),$(CURDIR)/../ProLeakServer))
export ProLeakServerDir := $(SERVER_DIR)/

UV_PY = uv run --no-project --python "$$(python3 tools/pin.py python)" --with "pytest==$$(python3 tools/pin.py pytest)"
PY_ENV = eval "$$(tools/py-env.sh)" && export PROLEAK_TEST_PYTHON PROLEAK_TEST_PYDLL PROLEAK_TEST_PYHOME

.PHONY: help
help:
	@echo "ProLeak: make <target>"
	@echo
	@echo "  Build"
	@echo "    build              the solution: ProLeak, its tools and the installer (Release)"
	@echo "    stubs              the game assemblies in refs/, built from refs/stubs (replaces"
	@echo "                       the ones there)"
	@echo "    deploy             build against the game's own assemblies and install into it"
	@echo "                       (GAME=folder, else the one Steam's libraries hold;"
	@echo "                       PLUGINS='[\"path\", ...]' installs plugins with it;"
	@echo "                       CONFIG=file or folder replaces those settings files;"
	@echo "                       TAGS=checkout whose v* tags give the version)"
	@echo "    deploy-print       the game folder, assemblies and version deploy would use"
	@echo "    package            dist/ProLeak_\$$VERSION.zip and its SHA256SUMS"
	@echo "    installers         installer-exe + installer-appimage"
	@echo "    installer-exe      installer/out/ProLeakSetup.exe"
	@echo "    installer-appimage installer/out/ProLeakSetup-x86_64.AppImage"
	@echo "    installer-msix     the Store package's folder, installer/out/layout"
	@echo "    docs               the site, strict, into site/"
	@echo "    docs-serve         a live preview of the site"
	@echo "    update-report      after a game update: what changed and what ProLeak needs, in"
	@echo "                       \$$UPDATES/<version>-<build>/report.md (GAME, BEFORE, STEPS, ...)"
	@echo
	@echo "  Check"
	@echo "    test               every suite CI runs: test-stubs test-cs test-python"
	@echo "                       test-tools test-ui test-install"
	@echo "    test-docs          the API reference tests, with the pinned griffelib"
	@echo "    check-all          test + test-docs + docs"
	@echo
	@echo "  Clean"
	@echo "    clean              bin/ obj/ dist/ site/ installer/out/ and Python caches"
	@echo "    distclean          clean + the docs plugin cache (.cache/) and python/.venv"
	@echo
	@echo "  Variables: VERSION=$(VERSION)  GAME=$(if $(GAME),$(GAME),<Steam's>)  SERVER_DIR=$(SERVER_DIR)"
	@echo "             PWSH=$(if $(PWSH),$(PWSH),<none>)"

.PHONY: build
build:
	dotnet build -c Release

.PHONY: stubs
stubs:
	tools/game-stubs.sh

.PHONY: deploy
DEPLOY_ARGS = $(if $(PLUGINS),--plugins '$(PLUGINS)') $(if $(CONFIG),--config "$(CONFIG)") $(if $(TAGS),--tags "$(TAGS)") $(if $(GAME),"$(GAME)")

deploy:
	tools/deploy.sh $(DEPLOY_ARGS)

.PHONY: deploy-print
deploy-print:
	@tools/deploy.sh --print $(DEPLOY_ARGS)

.PHONY: package
package:
	mkdir -p dist
	tools/package.sh "$(VERSION)" dist

.PHONY: installers
installers: installer-exe installer-appimage

.PHONY: installer-exe
installer-exe:
	installer/tools/build.sh exe --version "$(VERSION)"

.PHONY: installer-appimage
installer-appimage:
	installer/tools/build.sh appimage --version "$(VERSION)"

.PHONY: installer-msix
installer-msix:
	installer/tools/build.sh msix --version "$(VERSION)" $(if $(MSIX_RELEASE),--release "$(MSIX_RELEASE)")

.PHONY: update-report
update-report:
	@game="$(GAME)"; [ -n "$$game" ] || game=$$(tools/find-game.sh) || exit 1; \
	python3 tools/game-update.py --game "$$game" --out "$(UPDATES)" \
	  $(if $(MAPS),--maps "$(MAPS)") $(if $(RULES),--rules "$(RULES)") $(if $(BEFORE),--before "$(BEFORE)") \
	  $(if $(STEPS),--steps "$(STEPS)") $(if $(RULES_COMMAND),--rules-command '$(RULES_COMMAND)') \
	  $(if $(EXTRA_TESTS),--extra-tests '$(EXTRA_TESTS)')

.PHONY: docs
docs:
	tools/docs.sh build

.PHONY: docs-serve
docs-serve:
	tools/docs.sh serve

.PHONY: test
test: test-stubs test-cs test-python test-tools test-ui test-install

.PHONY: test-cs
test-cs:
	$(PY_ENV) && dotnet test -c Release

.PHONY: test-python
test-python:
	cd python && uv run --no-project --python "$$(python3 ../tools/pin.py python)" --with "pytest==$$(python3 ../tools/pin.py pytest)" \
	    --with "websockets==$$(python3 ../tools/pin.py websockets)" pytest -q

.PHONY: test-stubs
# ProLeak.Game built against the stubs in refs/stubs, as CI builds it, with refs/ left as it is.
test-stubs:
	tools/game-stubs.sh obj/game-stubs
	dotnet build src/ProLeak.Game -c StubsCheck -v q -nologo -p:GameAssembliesDir="$(CURDIR)/obj/game-stubs/"

.PHONY: test-tools
test-tools:
	$(UV_PY) pytest -q tools/tests

.PHONY: test-ui
test-ui:
	GAME="$(GAME)" node --test ui/tests/*.test.js

.PHONY: test-install
test-install:
	PWSH="$(PWSH)" tests/install/test_install.sh

.PHONY: test-docs
test-docs:
	uv run --no-project --python "$$(python3 tools/pin.py python)" --with "griffelib==$$(python3 tools/pin.py griffelib)" \
	    --with "pytest==$$(python3 tools/pin.py pytest)" python -m pytest -q tools/tests/test_apidoc.py

.PHONY: check-all
check-all: test test-docs docs

.PHONY: clean
clean:
	find src tests tools installer -type d \( -name bin -o -name obj \) -prune -exec rm -rf {} +
	rm -rf obj dist site installer/out
	find . -path ./.git -prune -o -type d \( -name __pycache__ -o -name .pytest_cache -o -name .ruff_cache \) \
	    -prune -exec rm -rf {} +
	@echo "removed the build outputs and Python caches"

.PHONY: distclean
distclean: clean
	rm -rf .cache python/.venv
	@echo "removed the docs plugin cache and python/.venv"
