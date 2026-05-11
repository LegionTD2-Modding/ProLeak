# proleak

The plugin API of [ProLeak](https://github.com/LegionTD2-Modding/ProLeak), the mod loader for
Legion TD 2. ProLeak carries this package inside the game and runs plugins against it; the copy
on PyPI gives an editor the same modules, signatures and docstrings, for completion and type
checks while writing a plugin.

```sh
pip install proleak
```

Outside the game every call that reaches the game raises an error, so the package is for
writing code, not for running it. The version matches ProLeak's: install the one your plugin's
`proleak:` range names.

The [documentation](https://proleak.org/) describes every module and has guides for writing
plugins.
