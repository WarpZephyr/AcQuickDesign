# AcQuickDesign
A program for editing AC designs live in memory.  

# Requirements
Make sure the .NET 9.0 runtime is installed or the terminal window will immediately close:  
https://dotnet.microsoft.com/en-us/download/dotnet/9.0  

Select ".NET Desktop Runtime" if you are on Windows and don't mind extra support for other .NET 9.0 programs using UI.  
Select ".NET Runtime" otherwise.  

Most users will need the x64 installer.  
I'm not sure if this program works on other operating systems or CPU architectures.  
This program has only been tested on Windows x64.  

# Compatibility
This program currently only supports US 1.35 Armored Core For Answer in RPCS3.  
Windows is the only tested version but linux *may* work.  

# Usage
To load and save designs using this tool...  
First save where your regulations are in the tool by doing the following...
1. Click on "File"  
2. Click on "Open Install Folder"  
3. Go to your RPCS3 folder where rpcs3.exe is located.  
4. Go to the following folders from here: "dev_hdd0/game/BLUS30187/USRDIR"  
5. Click "Select Folder"  

Now that we have our regulations potentially located,  
Next up is what must be done to load designs.  
1. Ensure Armored Core For Answer is started and is in a place where a save is loadable. (Not the title screen for example).  
2. Click "Process"  
3. Click "Quick Load"  

Now you should see a dropdown under "Process" contain "rpcs3".  
Design data should be loaded with part names visible.  
If not something went wrong.  

To save changes...  
1. Ensure you are not in the garage (It will overwrite your changes upon exiting).  
2. Click on "Process"  
3. Click on "Quick Save"  

To see the changes ingame...  
If in a menu...  
1. Change the menu or load into a level  
If in a level...  
1. Leave the level  

This tool is still a work-in-progress and can crash if used incorrectly.  

# Supported Games
| Game                     |  Platforms                                         |
| :----------------------- | :------------------------------------------------- |
| Armored Core 4           | <ul><li>- [ ] PS3</li><li>- [ ] Xbox 360</li></ul> |
| Armored Core For Answer  | <ul><li>- [x] PS3</li><li>- [ ] Xbox 360</li></ul> |
| Armored Core V           | <ul><li>- [ ] PS3</li><li>- [ ] Xbox 360</li></ul> |
| Armored Core Verdict Day | <ul><li>- [ ] PS3</li><li>- [ ] Xbox 360</li></ul> |

# Building
This project requires the following libraries to be cloned alongside it.  
Place them in the same top-level folder as this project.  
These dependencies may change at any time.  
```
git clone https://github.com/WarpZephyr/AcSaveFormats.git  
git clone https://github.com/WarpZephyr/Edoke.git  
```

# Credits
Massive thanks to [DrSwizzler](https://github.com/Shadowth117/DrSwizzler) for support loading Xbox 360 texture files.  
Massive thanks to [Smithbox](https://github.com/vawser/Smithbox) for font handling to display japanese characters and ImGui guidance.