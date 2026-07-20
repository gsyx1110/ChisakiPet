# GitHub 上传与更新指南(ChisakiPet)

仓库地址:**<https://github.com/gsyx1110/ChisakiPet>**(账号 `gsyx1110`,公开仓库)

本文件夹 `D:\ChisakiPet` 就是本地 git 仓库,与 GitHub 已连接完成:登录凭据已保存、代理已配置、大文件已走 LFS。日常只需要看第 1、2 节。

## 1. 日常上传(改了任何文件之后)

在本文件夹打开终端,三条命令:

```powershell
git add -A                    # 暂存所有改动
git commit -m "说明这次改了什么"
git push                      # 上传到 GitHub
```

常用查看命令:

```powershell
git status         # 有哪些改动还没提交
git log --oneline  # 提交历史
git lfs ls-files   # 哪些大文件由 LFS 管理
```

## 2. 更新源码(重要:源码有两份!)

源码的**原始开发目录**在:

```
D:\CodexWorktrees\Playground\chisaki-desktop-pet\chisaki-desktop-pet
```

那边**不是** git 仓库,改动不会自动出现在这里。在那边改完代码后,先同步过来再提交:

```powershell
robocopy "D:\CodexWorktrees\Playground\chisaki-desktop-pet\chisaki-desktop-pet" "D:\ChisakiPet" /E /XD bin obj artifacts .local-nuget .git
cd D:\ChisakiPet
git add -A
git commit -m "更新源码:xxx"
git push
```

> robocopy 的 `/XD` 排除了编译垃圾(`bin`、`obj`,约 400 MB)、构建产物(`artifacts`)和离线包源(`.local-nuget`),这些按项目 `.gitignore` 不入库。
>
> ⚠️ `.local-nuget`(126 MB)没有上传到 GitHub。README 的离线构建依赖它,别人克隆仓库后需要自行准备;想把它也传上去的话,需从 `.gitignore` 删掉那一行并重新提交。

新编译出的 exe 想更新到仓库,把 `artifacts\portable\ChisakiPet.App.exe` 和 `artifacts\installer\ChisakiPet-Setup-<版本>.exe` 复制到本文件夹根目录覆盖,再按第 1 节提交即可(exe 自动走 LFS)。

## 3. 发布新版本(推荐用 Release 而不是仓库存 exe)

GitHub Releases 单文件上限 2 GB、下载不占 LFS 配额,适合发布安装包。gh CLI 已安装(2.96.0),首次使用先登录一次:

```powershell
gh auth login    # 选 GitHub.com → HTTPS → Yes → Login with a web browser
```

然后发布:

```powershell
gh release create v1.0.0 ChisakiPet-Setup-1.0.0.exe ChisakiPet.App.exe --title "v1.0.0" --notes "首个发布版本"
```

以后 exe 每出新版本都会占一份新的 LFS 存储(免费额度 GB 级),如果版本发得多,建议改为:仓库只放源码,exe 只发 Release。

## 4. 登录与网络问题排查(本机实测经验)

- **弹出 "Connect to GitHub" 登录窗口** → 点灰色的 **Sign in with a code**(设备码方式),在浏览器打开的 github.com/login/device 页面输入代码并授权。
  **不要**点蓝色的 "Sign in with your browser" —— 浏览器回调方式在本机代理环境下反复失败,还会弄丢已存凭据;设备码方式一次成功。
- **push 卡住 / 超时** → GitHub 必须走代理。本仓库已配置 `http.proxy = http://127.0.0.1:7890`(repo 级)。若代理端口变了:

  ```powershell
  git config http.proxy http://127.0.0.1:新端口
  ```

  推送 230 MB 大文件时代理节点速度很关键,慢节点会拖到数小时,先在代理软件里切个快节点。
- **push 报 `exceeds GitHub's file size limit of 100.00 MB`** → 该文件没走 LFS。检查 `.gitattributes` 是否覆盖了它的后缀,规则要在 `git add` 之前就位。
- **winget / 直连下载 GitHub 文件卡死** → winget 的下载服务不走系统代理,改用 `Invoke-WebRequest -Uri 链接 -OutFile 文件 -Proxy http://127.0.0.1:7890`。

## 5. 换电脑 / 重新克隆

新环境装好 Git、Git LFS、GitHub CLI 并 `gh auth login` 后:

```powershell
git lfs install
gh repo clone gsyx1110/ChisakiPet
```

克隆后记得按需配置代理(第 4 节),并自行准备 `.local-nuget` 才能按 README 离线构建。

## 6. 首次搭建记录(2026-07-20,仅供参考)

当时做过的事,新项目可照此流程:

1. `git init -b main` 初始化仓库;`git lfs install` + `git lfs track "*.exe"` 让大文件走 LFS(GitHub 拒绝 >100 MB 普通文件)。
2. 在 <https://github.com/new> 网页创建空仓库(不勾选 README 等初始化选项)。
3. `git remote add origin https://github.com/用户名/仓库名.git` 关联远程 —— 注意用户名以 GitHub 页面右上角头像里显示的为准(本账号是 `gsyx1110`,不是邮箱前缀)。
4. `git config http.proxy http://127.0.0.1:7890` 配置代理。
5. `git push -u origin main` 首次推送,弹窗登录用**设备码**方式。
6. 源码从开发目录 robocopy 过来(排除编译垃圾)后提交推送。
