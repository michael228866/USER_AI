@echo off
rem Opens the shared friends list review window (admin only).
powershell -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "%~dp0shared_friends_admin.ps1"
