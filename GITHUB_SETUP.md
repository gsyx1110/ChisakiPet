# GitHub 连接与推送指南

本文档说明如何把本文件夹(ChisakiPet)连接到 GitHub,以及日常如何提交和推送。

## 当前状态(已替你完成的部分)

- 本文件夹已执行 `git init`,是一个本地 Git 仓库,默认分支为 `main`。
- 已安装并启用 **Git LFS**(大文件存储),`.gitattributes` 中配置了 `*.exe` 走 LFS。
  这是必须的:GitHub 拒绝超过 100 MB 的普通文件,而 `ChisakiPet.App.exe` 约 175 MB。
- 所有文件已完成首次提交(commit)。
- GitHub CLI(`gh` 命令)已通过 winget 安装。

**只剩两步没有做,因为需要你本人登录 GitHub:见下面第 2、3 节。**

## 1. 前置条件

| 工具 | 用途 | 状态 |
|------|------|------|
| Git | 版本控制 | ✅ 已安装 |
| Git LFS | 大文件(exe)托管 | ✅ 已安装并配置 |
| GitHub CLI (`gh`) | 命令行创建仓库、登录 | ✅ 已安装(新开终端才能识别) |
| GitHub 账号 | 托管代码 | 需自备,注册地址 <https://github.com/signup> |

> 中国大陆网络环境下访问 GitHub 可能不稳定。如果推送超时,可为 Git 配置代理(把 7890 换成你自己的代理端口):
>
> ```powershell
> git config --global http.proxy http://127.0.0.1:7890
> git config --global https.proxy http://127.0.0.1:7890
> ```
>
> 取消代理:`git config --global --unset http.proxy`(https 同理)。

## 2. 登录 GitHub(只需做一次)

**新开一个 PowerShell 窗口**(让 `gh` 命令生效),运行:

```powershell
gh auth login
```

按提示选择:

1. **What account do you want to log into?** → `GitHub.com`
2. **Preferred protocol?** → `HTTPS`
3. **Authenticate Git with your GitHub credentials?** → `Yes`
4. **How would you like to authenticate?** → `Login with a web browser`
5. 记下终端显示的一次性代码(形如 `XXXX-XXXX`),回车后浏览器会打开,粘贴代码并授权。

验证是否登录成功:

```powershell
gh auth status
```

## 3. 创建远程仓库并推送(在本文件夹执行)

```powershell
cd D:\ChisakiPet
gh repo create ChisakiPet --private --source=. --push
```

- `--private` 表示私有仓库;想公开就换成 `--public`。
- 该命令会自动:在你的 GitHub 账号下新建 `ChisakiPet` 仓库 → 添加为 `origin` 远程 → 推送 `main` 分支(含 LFS 大文件,约 230 MB,首次推送需要一些时间)。

完成后用浏览器打开仓库:

```powershell
gh repo view --web
```

## 4. 日常提交与推送

以后每次修改文件后:

```powershell
git add -A                 # 暂存所有改动
git commit -m "说明这次改了什么"
git push                   # 推送到 GitHub
```

常用查看命令:

```powershell
git status        # 当前改动
git log --oneline # 提交历史
git lfs ls-files  # 哪些文件由 LFS 管理
```

## 5. 关于大文件(exe)的重要说明

- GitHub 普通文件上限 **100 MB**;超过 50 MB 会警告。本仓库用 Git LFS 绕过该限制。
- 免费账号的 LFS 有**存储和每月下载带宽配额**(GB 级别),超出需付费。exe 每提交一个新版本都会占用一份新的 LFS 存储。
- **更推荐的发布方式**:安装包不放进仓库,而是发布到 GitHub Releases(单文件最大 2 GB,下载不占 LFS 配额):

  ```powershell
  gh release create v1.0.0 ChisakiPet-Setup-1.0.0.exe ChisakiPet.App.exe --title "v1.0.0" --notes "首个发布版本"
  ```

  如果以后源代码也放进这个仓库,建议把 exe 从仓库中移除、只走 Releases 发布。

## 6. 不用 GitHub CLI 的替代方法(网页方式)

1. 浏览器打开 <https://github.com/new>,填写仓库名 `ChisakiPet`,**不要**勾选任何初始化选项(README/.gitignore/License),点 Create repository。
2. 回到本文件夹执行(把 `你的用户名` 换成实际 GitHub 用户名):

   ```powershell
   git remote add origin https://github.com/你的用户名/ChisakiPet.git
   git push -u origin main
   ```

3. 首次推送会弹出浏览器登录窗口(Git Credential Manager),登录一次后凭据会保存,以后不再询问。

## 7. 常见问题

- **`gh` 提示不是命令** → 刚装完需要新开终端窗口;仍不行则重启电脑或检查 winget 安装是否成功。
- **push 报 `this exceeds GitHub's file size limit of 100.00 MB`** → 说明该文件没走 LFS。确认 `.gitattributes` 里有对应规则,且文件是在规则生效后才 `git add` 的。
- **push 卡住/超时** → 大概率是网络问题,参考第 1 节配置代理后重试。
- **换了电脑想继续开发** → 新电脑装好 Git、Git LFS、gh 并登录后,执行 `gh repo clone 你的用户名/ChisakiPet` 即可。
