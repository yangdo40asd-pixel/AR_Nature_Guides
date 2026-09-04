Week 3 Character Sprite Assignment
===================================

This directory contains character sprites for the Week 3 pivot implementation.

Character Roles:
- char_idle.png: Idle/default character (astronaut with watering can) - used for default state
- char_success.png: Success character (lemon character) - shown when YOLO detection succeeds
- char_fail.png: Fail character (pink flower detective character) - shown when YOLO detection fails or times out

Usage:
These sprites are loaded by CharacterARPresenter.cs at runtime and displayed at fixed screen-space positions.

Original images:
1. idle_or_1.png → char_idle.png (astronaut mascot with watering can)
2. char_2.png → char_success.png (yellow lemon character with green leaf)
3. char_3.png → char_fail.png (pink tulip detective character with magnifying glass)

Import Settings:
All sprites should be imported with:
- Texture Type: Sprite (2D and UI)
- Sprite Mode: Single
- Pixels Per Unit: 100
- Filter Mode: Bilinear
- Compression: Normal Quality
