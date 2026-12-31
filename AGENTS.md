# 仓库约定

## 仓库目录不是小狼毫的工作目录

本仓库只是小狼毫配置和词库的源码仓库，小狼毫运行时并不读取这个目录。在本仓库里修改词库，或者 `git pull` 拉到了新的词库，小狼毫都不会自动生效，必须把文件同步到小狼毫的用户目录并重新部署。

- 用户目录以注册表 `HKCU\Software\Rime\Weasel` 下的 `RimeUserDir` 为准；读不到时默认是 `%APPDATA%\Rime`。当前这台机器是 `C:\Users\Administrator\AppData\Roaming\Rime`。
- `user-data/` 里的内容对应用户目录的根目录（例如 `user-data/wubi86_extra.dict.yaml` 对应 `<用户目录>\wubi86_extra.dict.yaml`）。不要把整个仓库或 `user-data/` 无差别镜像覆盖到用户目录，用户目录下的 `build/`、`*.userdb/`、`user.yaml`、`installation.yaml` 等运行时数据仓库里不管。

## 拉取词库或配置后自动应用到本机

只要在本机执行了 `git pull`（或 fetch 后合并远端提交）且 `user-data/` 下有文件变化，就要自动完成下面的同步和部署，不要只汇报“已拉取最新”就停下：

1. **先备份**：把用户目录里本次会被改动的同名文件复制到 `<用户目录>\backups\repo-sync-yyyyMMdd-HHmmss\`。
2. **`custom_phrase.dict.yaml` 只合并不覆盖**：本机的造词后台会直接往用户目录的这个文件里写新词，其中可能有还没提交回仓库的词条。把仓库新增的词条合并进用户目录的文件，保证用户目录原有词条一个不少（按“文字 + 编码”判断同一条目，避免重复行）。如果发现用户目录有仓库还没收录的自造词，同步后在回复里顺带说明。
3. **复制其他变更文件**：`user-data/` 下其余有变更的文件（`*_extra.dict.yaml`、`*.custom.yaml`、`lua/` 下的脚本等）按相对路径复制到用户目录。如果变更涉及正在运行的 `ManualPhrase.Manager.exe` 导致文件被占用，先结束该进程再复制，然后运行用户目录里的 `extensions\manual_phrase\重启造词后台.vbs` 把它拉起来。只改词库或 `.yaml`、`.lua` 不需要重启造词后台。
4. **重新部署**：找到正在运行的 `WeaselServer.exe` 所在目录（PowerShell 里用 `Split-Path (Get-Process WeaselServer).Path` 获取，不要写死 `C:\Program Files` 下的路径），运行该目录下的 `WeaselDeployer.exe`，参数为 `/deploy`，并等待进程退出。
5. **确认生效**：检查 `<用户目录>\build\` 下对应词库的 `*.table.bin` 修改时间已更新到本次部署之后，再告知用户已生效。重新部署会重建输入会话，终端类程序按既有配置回到英文是正常现象。

## 提交词库改动

- 词库和配置更新直接提交到 `main` 的 `user-data/` 目录，不要为传词库另开分支，尤其不要建没有共同祖先的孤儿分支放 `.dict.yaml`。
- 提交 `custom_phrase.dict.yaml` 前先对比用户目录里的同名文件：用户目录多出来但仓库还没有的自造词，一并合回仓库，避免下次部署或换机同步时丢掉。
