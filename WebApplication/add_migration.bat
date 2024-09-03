::cd Api.Migrations.Npgsql
::dotnet ef migrations add Foobar --startup-project "../Api" -- --ConnectionStringKey "Npgsql"

@echo off

setlocal enabledelayedexpansion

set base_dir=%cd%

set /a length=2
set keys[0]=SqlServer
set keys[1]=Npgsql

set migration_name=""

if "%~1"=="" (
	echo No argument provided.
) else (
	set migration_name=%1
	echo !migration_name!
)

set /a total=!length! - 1

for /L %%i in (0,1,%total%) do (
	cd !base_dir!
	set key=!keys[%%i]!
	set relative_dir="./Api.Migrations.!key!"
	cd !relative_dir!
	
	echo !cd!
	
	if not !migration_name!=="" (
		dotnet ef migrations add !migration_name! --startup-project "../Api" -- --ConnectionStringKey !key!
	)
)
