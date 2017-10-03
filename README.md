<img src="https://cdn2.scratch.mit.edu/get_image/gallery/979250_200x130.png" width="200" />™
============================================================================================

The minimal package manager that can handle all kinds of stuff from anywhere — and generate C# solutions — and more!

* Simple package management suitable for build systems.
* Simple file format suitable for config files (and stuff files).
* C# solution generator for dogs — but you can use it too.
* Designed for cross-platform: Platform specific stuff is supported off the shelf.
* Small footprint: &lt; 96KB single-file .NET executable.

**Table of Contents**

1. [Background](#background)
2. [Frequently Asked Questions](#frequently-asked-questions)
3. [Command Line Reference](#command-line-reference)
4. [Stuff™ File Format](#stuff-file-format)

**Build instructions**

| Windows         | Mono          | IDE              |
|-----------------|---------------|------------------|
| Run `build.bat` | Run `msbuild` | Open `stuff.sln` |

### Background

At Fuse, we use Stuff™ for modularizing code repositories and CI build pipelines. When a "Upload"
build is triggered, Stuff™ packs build artifacts in zip files and uploads to our CDN. The CDN
returns URLs back to Stuff™ who stores them in a *.stuff* file, along with some meta data that makes
it possible to download different stuff on different platforms if desirable. This simple text file
is added to repositories where the artifacts are needed, and a build script invokes Stuff™ to process
the file and restore the stuff — prebuilt and ready for action. This is both faster and simpler than
using submodules in git and building the same code over and over again, and much better than adding
huge binaries to your source code repositories (yuck). In addition, Stuff™ is designed for
cross-platform which was the main motivation behind the project, as we couldn't find any existing
tools able to handle our platform specific stuff in a satisfying way.

Stuff™ works with anything that's stored in a zip on a web server. We've used Dropbox for storage
in the past. Stuff™ will do some packing optimizations where it replaces duplicate files with
symbolic links. This saves roughly 120MB on one of our tool builds because of duplicated binaries,
and these binaries are quite large. File attributes are also properly preserved.

### Frequently Asked Questions
```
Q: What if CDN goes down? Do we support mirrors?
A: Nope. But if hell breaks loose there are workarounds. Use the STUFF_SHARE environment
   variable to set up a secondary location which contains the needed files. Also, Stuff™
   uses a local cache located at %TEMP%\.stuff which can be populated using another cache
   snatched from the build server or a colleague.
```

### Command Line Reference

##### $ stuff
```
Usage: stuff COMMAND [args]
  or   stuff --version

Available commands
  install     Downloads and installs stuff in .STUFF file(s)
  clean       Removes stuff installed by .STUFF file(s)
  pack        Builds .ZIP and .STUFF-UPLOAD file(s)
  push        Uploads .STUFF-UPLOAD file(s) to a remote server
  gc          Deletes files older than specified number of days from the download cache
  sln         Generates C# .SLN file(s)
  symlink     Finds duplicate files in a directory tree and replaces them with symlinks

Type "stuff COMMAND --help" to get instructions for a command
```

##### $ stuff install
```
Usage: stuff install [directory|file|glob ...]

Downloads and installs stuff in .STUFF file(s).
By default this will install all .STUFF files found in current directory.

Available options
  -a, --all               Expand all if/else blocks -- everything is true
  -f, --force             Don't early out if up-to-date, replace all directories
  -D, --define=STRING     Add define
  -U, --undefine=STRING   Remove define

Common defines
  WINDOWS WIN32 OSX DARWIN MAC LINUX UNIX ARM X86 X64

System defines
  WINDOWS WIN32 X64

System environment
  STUFF_CACHE      %TEMP%\.stuff (garbage collected)
  STUFF_SHARE      (disabled)

Use the STUFF_SHARE environment variable if you need redundancy.
This can be a network location shared in a LAN, for instace.
```

##### $ stuff clean
```
Usage: stuff clean [directory|file|glob ...]

Removes stuff installed by .STUFF file(s).
By default this will clean all .STUFF files found in current directory.
```

##### $ stuff pack
```
Usage: stuff pack [options] [input-directory]

Builds .ZIP and .STUFF-UPLOAD file(s).
By default this will pack the current directory.

Available options
  -n, --name=STRING       Specify .STUFF-UPLOAD name
  -c, --condition=STRING  Install stuff only if this STRING [optional]
  -s, --suffix=STRING     Append suffix to .ZIP file(s) [optional]
  -o, --out-dir=PATH      Specify output directory [optional]
  -i, --install-dir=PATH  Specify installation directory [optional]
  -m, --modular           Modular mode: Build multiple packages using .STUFF-PACK files
```

##### $ stuff push
```
Usage: stuff push [options] [directory|file|glob ...]

Uploads .STUFF-UPLOAD file(s) to a remote server.

Available options
  -u, --url=URL           Remote server for .ZIP files
  -t, --api-token=STRING  Sets X-API-Token header [optional]
  -o, --out-dir=PATH      Output directory for .STUFF file(s) [optional]
```

##### $ stuff gc
```
Usage: stuff gc [options] [number-of-days]

Deletes files older than specified number of days from the download cache.
By default this deletes files that aren't used in the last 14 days.

Available options
  -s, --share             Clean STUFF_SHARE instead of the local cache

System environment
  STUFF_CACHE      %TEMP%\.stuff (garbage collected)
  STUFF_SHARE      (disabled)

Nothing is deleted from STUFF_SHARE by default.
```

##### $ stuff parse
```
Usage: stuff parse [directory|file|glob ...]

Available options
  -a, --all               Expand all if/else blocks -- everything is true
  -D, --define=STRING     Add define
  -U, --undefine=STRING   Remove define

Common defines
  WINDOWS WIN32 OSX DARWIN MAC LINUX UNIX ARM X86 X64

System defines
  WINDOWS WIN32 X64
```

##### $ stuff sln
```
Usage: stuff sln [directory|file|glob ...]

Generates C# .SLN file(s).
By default this will generate all .STUFF-SLN files found in current directory.

Available options
  -a, --all               Expand all if/else blocks -- everything is true
  -f, --force             Don't early out if up-to-date, replace solution
  -o, --out=PATH          Specify output filename for .SLN [optional]
  -b, --build=INT         Specify build number for AssemblyVersion [optional]
  -c, --commit=STRING     Specify commit number for AssemblyConfiguration [optional]
  -n, --version=STRING    Specify version number for AssemblyVersion [optional]
  -D, --define=STRING     Add define
  -U, --undefine=STRING   Remove define

Common defines
  WINDOWS WIN32 OSX DARWIN MAC LINUX UNIX ARM X86 X64

System defines
  WINDOWS WIN32 X64
```

##### $ stuff symlink
```
Usage: stuff symlink <directory>

Finds duplicate files in a directory tree and replaces them with symlinks.
```

### Stuff™ File Format

**Constants**
```
ARM DARWIN LINUX MAC OSX UNIX WIN32 WINDOWS X64 X86
```

**Syntax**
*(Serving suggestion)*
```javascript
/* Booleans */
True: true
False: false

/* Numbers */
Int: 4096
Hex: 0x7fff
Double: 22.5
Version: 0.1.108

/* Strings */
Literal: "Hello World \\\"\'\0\a\b\f\n\r\t\v"
Syntax: "+ - _ . / $ % ( ) LETTER DIGIT"
Null: null

// Example: Configuration
FooExe: Source/Foo/bin/$(Configuration)/foo.exe

// Example: Package download
Packages/Bar: "http://cdn.stuff.net/packages/bar-0.1.108.zip"

/* Arrays */
SearchPaths: [
    Foo/Libraries
    Bar/Libraries
    Baz/Libraries
]

Mirrors: [
   "http://cdn.stuff.com"
   "http://cdn.stuff.org"
]

Identity: [
    [1 0 0 0]
    [0 1 0 0]
    [0 0 1 0], // Optional ,
    [0 0 0 1]
]

// Example: Package specifier
Packages/Foo: [Foo 0.1.108]

/* Branches */
// Example: Platform specific directory
if WIN32 {
    SomeDirectory: %PROGRAMDATA%/Somewhere
} else {
    SomeDirectory: /usr/share/somewhere
}

// Example: Platform specific download
if LINUX && X86 {
    Packages/Baz: "http://cdn.stuff.net/packages/baz-0.1.108-linux-x86.zip"
}
if LINUX && X64 {
    Packages/Baz: "http://cdn.stuff.net/packages/baz-0.1.108-linux-x64.zip"
}
```

**Specification**

* [Parser](https://github.com/fusetools/Stuff/blob/master/Stuff/Format/Parser.cs)
* [Lexer](https://github.com/fusetools/Stuff/blob/master/Stuff/Format/Lexer.cs)
