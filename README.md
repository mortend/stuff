Stuff
=====
A universal package system that can handle all kinds of stuff from anywhere. 

We use it for modularizing our git repositories and build pipelines in TeamCity. When someone 
triggers an upload build in TeamCity, Stuff packs it down into several zip files which are 
transmitted to Cortex. Cortex sends zip URLs back to Stuff who stores them in a `RepoName.stuff` 
file. This `RepoName.stuff` can then be put on other repositories where a build script can use Stuff 
to process the file and restore the stuff - prebuilt and ready for action.

Stuff works with anything that has a URL and is stored in a zip. Previously, we've used Dropbox for
storage. Stuff will do some packing optimizations where it finds duplicate files and replaces them 
with symbolic links. This saves roughly 120MB on our final OS X tool install because of some 
duplicate binaries, and these binaries are quite large. File attributes are also properly preserved.

Later we're likely to use Stuff for automatic updates of the compiler and libraries.

The final executable is 54KB. That's 10KB short. :)

### $ stuff --version
```
Nazareth Stuff System
```

### $ stuff --help
```
Usage: stuff <command> <args>
  or   stuff --version

Available commands:
   install    Downloads and installs stuff defined by *.stuff files
   pack       Packs stuff in zip file(s) and creates *.stuff-upload file
   upload     Uploads stuff to remote server based on *.stuff-upload files
   gc         Deletes files older than specified number of days from download cache

Type `stuff <command> --help` to get instructions for a command
```

### $ stuff install --help
```
Usage: stuff install <directory/file/glob> ...

Downloads and installs stuff defined by *.stuff files
```

### $ stuff pack --help
```
Usage: stuff pack [options] <input directory>

Packs stuff in zip file(s) and creates *.stuff-upload file

Available options:
   --name=         Specify resulting *.stuff-upload name
   --suffix=       Append suffix to zip filename(s) (optional)
   --output-dir=   Specify output directory (optional)
   --install-dir=  Specify installation directory (optional)
   --modular       Enable modular mode (creates multiple zips based on *.stuff-pack files)
```

### $ stuff upload --help
```
Usage: stuff upload [options] <directory/file/glob> ...

Uploads stuff to remote server based on *.stuff-upload files

Available options:
   --url=          Remote server for *.zip files
   --output-dir=   Output directory for *.stuff file (optional)
   --indent=       Number of spaces for indentation in resulting *.stuff file (optional)
```

### $ stuff gc --help
```
Usage: stuff gc <number-of-days>

Deletes files older than specified number of days from download cache
```
