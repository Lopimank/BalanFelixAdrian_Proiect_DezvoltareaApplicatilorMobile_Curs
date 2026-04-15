# BalanFelixAdrian_Proiect_DezvoltareaApplicatilorMobile_Curs
# Android Project

## Student Information
**Name:** Balan Felix Adrian  
**Student ID:** 1275 
**Course:** Dezvoltarea aplicațiilor mobile (INFO II, Grupa 1)  

## Project Title
BurnTrack

## Description
BurnTrack is an advanced mobile application designed to help users track their daily caloric intake and macronutrients (Proteins, Carbs, Fats). It utilizes a hybrid Client-Server architecture, combining an Android frontend with a custom multithreaded C# backend server and Firebase for dynamic IP routing.

## Features
- Real-time macronutrient tracking with animated visual progress (30/40/30 split).
- Custom multithreaded TCP server for rapid, low-latency data synchronization.
- Dynamic IP Discovery using Firebase Realtime Database (no hardcoded server IPs).
- Secure user authentication via Firebase Auth.
- Food database search and meal logging with persistent SQLite storage on the server side.

## Screenshots
*(Add screenshots here - Drag and drop your Login, Dashboard, and Add Food images directly into GitHub to display them)*

## Technologies Used
- Java
- Android SDK
- C# .NET (Backend Server)
- SQLite (Server Database)
- Firebase Authentication & Realtime Database
- TCP Sockets

## How to Run
1. Clone repository.
2. Open the `BurnTrack_Server` folder in Visual Studio and run the C# console application to start the TCP Listener and update Firebase.
3. Open the `BurnTrack_Android` folder with Android Studio.
4. Let Gradle sync and download dependencies.
5. Run on an emulator (automatically routes to `10.0.2.2`) or a physical device connected to the same Wi-Fi network.
