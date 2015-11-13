Nazareth Stuff™ System
======================

A universal package manager that can handle all kinds of stuff from anywhere.

We use it for modularizing our git repositories and build pipelines in TeamCity. When someone
triggers an upload build in TeamCity, Stuff™ packs it down into several zip files which are
transmitted to Cortex. Cortex sends zip URLs back to Stuff™ who stores them in a file called
`RepoName.stuff`. This file can then be put on other repositories where a build script can use
Stuff™ to process the file and restore the stuff — prebuilt and ready for action.

Stuff™ works with anything that has a URL and is stored in a zip. Previously, we've used Dropbox for
storage. Stuff™ will do some packing optimizations where it finds duplicate files and replaces them
with symbolic links. This saves roughly 120MB on our final OS X tool install because of some
duplicate binaries, and these binaries are quite large. File attributes are also properly preserved.

Later we're likely to use Stuff™ for automatic updates of the compiler and libraries.

The final executable is 58,5KB. :)

### Frequently Asked Questions
```
Q: What if CDN goes down? Do we support mirrors?
A: Nope. But if hell breaks loose there are workarounds. Stuff™ uses a local cache
   located at %LOCALAPPDATA%\StuffCache that can be populated using another cache
   snatched from TeamCity or a colleague. We might implement a mirror feature in
   the future if that should become necessary.
```

### Command Line Reference

##### $ stuff --version
```html
Nazareth Stuff System version 1.0
Copyright (C) 2015 Fusetools
```

##### $ stuff --help
```html
Usage: stuff COMMAND [args]
  or   stuff --version

Available commands:
  install     Downloads and installs stuff defined by *.stuff files
  pack        Packs stuff in zip file(s) and creates *.stuff-upload file
  upload      Uploads stuff to remote server based on *.stuff-upload files
  gc          Deletes files older than specified number of days from download cache

Type 'stuff COMMAND --help' to get instructions for a command
```

##### $ stuff parse --help
```html
Usage: stuff parse <directory|file|glob> ...

Available options:
  -a, --all           Expand all if/else blocks (everything is true)
```

##### $ stuff install --help
```html
Usage: stuff install <directory|file|glob> ...

Downloads and installs stuff defined by *.stuff files

Available options:
  -a, --all           Expand all if/else blocks (everything is true)
  -f, --force         Replace target directories, instead of early out
```

##### $ stuff pack --help
```html
Usage: stuff pack [options] <input-directory>

Packs stuff in zip file(s) and creates *.stuff-upload file

Available options:
  --name=VALUE        Specify *.stuff-upload name
  --suffix=VALUE      Append suffix to zip filename(s) [optional]
  --output-dir=PATH   Specify output directory [optional]
  --install-dir=PATH  Specify installation directory [optional]
  --modular           Enable modular mode (creates multiple zips based on *.stuff-pack files)
```

##### $ stuff upload --help
```html
Usage: stuff upload [options] <directory|file|glob> ...

Uploads stuff to remote server based on *.stuff-upload files

Available options:
  --url=URL           Remote server for *.zip files
  --api-token=KEY     Sets X-API-Token header [optional]
  --output-dir=PATH   Output directory for *.stuff file [optional]
```

##### $ stuff gc --help
```html
Usage: stuff gc <number-of-days>

Deletes files older than specified number of days from download cache
```

### Stuff™ File Format

**Syntax**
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

**Constants**
```
DARWIN LINUX MAC OSX UNIX WIN32 WINDOWS X64 X86
```

**Specification**

* [Parser](https://github.com/fusetools/Stuff/blob/master/Stuff/Format/StuffFile.cs)
* [Lexer](https://github.com/fusetools/Stuff/blob/master/Stuff/Format/Lexer.cs)
