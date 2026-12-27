MONO    ?= mono
MSBUILD ?= msbuild
CONFIG  ?= Release

.PHONY: all build debug run clean rebuild

all: build

build:
	$(MSBUILD) RunUO.sln /p:Configuration=$(CONFIG) /m

debug:
	$(MSBUILD) RunUO.sln /p:Configuration=Debug /m

run: build
	$(MONO) RunUO.exe

clean:
	rm -rf Server/obj Server/bin Scripts/obj Scripts/bin Scripts/Output
	rm -f RunUO.exe RunUO.pdb RunUO.exe.config

rebuild: clean build
