# Pipeline Process Guide

> อธิบาย workflow ทั้งหมดของ `dotnet-cicd-demo` ตาม diagram และวิธีทำให้ได้ผลลัพธ์แต่ละส่วน

---

## ภาพรวม Pipeline

```
Dev Team
  │
  ├─► feature/xxx ──► [1] Dev CI
  │       │               └─ Build (Dev Env)
  │       │               └─ Simulate Firebase Dev Distribute
  │       │
  └─► Pull Request ──► [2] Code Quality (PR)
          │               ├─ Build (Tester Env)
          │               ├─ Changesets auto-versioning
          │               └─ Delete feature branch on merge
          │
        main ────────────────────────────────────────────────────────┐
          │                                                           │
  ┌───────┴──────────────────────────────┐                           │
  │      App Distribute Process          │                           │
  │                                      │                           │
  │  stg-v*  ──► [3] Staging Deploy      │   Bug found → Hot fix ───┘
  │               ├─ Build (staging Env) │
  │               ├─ Firebase (prod)     │
  │               └─ Notify Testers      │
  │                                      │
  │  prod-v* ──► [4] Production Deploy   │
  │               ├─ Build (prod Env)    │
  │               ├─ Sign & Package      │
  │               └─ Release Stage       │
  │                                      │
  │  sand-v* ──► [5] Sandbox Deploy      │
  │               ├─ Build (sandbox Env) │
  │               └─ Deploy Sandbox      │
  └──────────────────────────────────────┘
```

---

## 1. Development Process

**Workflow file:** `.github/workflows/1-dev-ci.yml`

### เมื่อไหร่ถึง trigger?
Push ขึ้น branch ที่ขึ้นต้นด้วย `feature/`

```bash
git checkout -b feature/my-new-feature
# ... code ...
git push origin feature/my-new-feature
```

### ขั้นตอนใน workflow
| Step | คำอธิบาย |
|------|---------|
| Build · Dev Env | `dotnet build` + smoke test ด้วย `APP_ENV=dev` |
| Dev Distribute (simulated) | แสดง log จำลองการ upload ขึ้น Firebase Dev |

### ผลลัพธ์ที่ได้
- Build artifact อยู่ใน GitHub Actions artifacts (เก็บ 3 วัน)
- Log แสดง `✓ Uploaded to Dev Distribute`

---

## 2. Code Quality Process

**Workflow file:** `.github/workflows/2-code-quality-pr.yml`

### เมื่อไหร่ถึง trigger?
- **PR jobs:** เปิด Pull Request เข้า `main`
- **Changeset/patch jobs:** merge เข้า `main` (push)

### ขั้นตอนการทำ PR

**ก. เพิ่ม changeset ก่อน push PR:**
```bash
# ต้องมี Node.js ในเครื่อง
npm install
npx changeset
# → เลือก bump type: patch / minor / major
# → เขียน summary ของการเปลี่ยนแปลง
# → ไฟล์ .changeset/xxx.md ถูกสร้าง
git add .changeset/
git commit -m "feat: add changeset for new feature"
git push origin feature/my-new-feature
```

**ข. เปิด Pull Request:**
```bash
gh pr create --title "feat: my new feature" --base main
```

**ค. workflow ที่รัน (ฝั่ง PR):**
| Step | คำอธิบาย |
|------|---------|
| Build · Tester Env | `dotnet build` Release + smoke test |
| Upload artifact | เก็บ tester build ไว้ 7 วัน |

**ง. workflow หลัง merge (ฝั่ง main):**
| Step | คำอธิบาย |
|------|---------|
| Changesets · Auto Versioning | ตรวจ `.changeset/*.md` แล้วเปิด "Version PR" อัตโนมัติ |
| Patch DemoApp.csproj | อ่าน version จาก `package.json` → patch `<Version>` ใน `.csproj` |
| Delete feature branch | ลบ `feature/xxx` branch อัตโนมัติหลัง merge |

### Version PR คืออะไร?
Changesets Action จะเปิด PR ชื่อ **"chore: version packages"** โดยอัตโนมัติ  
PR นี้จะ bump `"version"` ใน `package.json` และอัปเดต `CHANGELOG.md`  
เมื่อ merge Version PR แล้ว job `patch-csproj-version` จะ sync `<Version>` ใน `.csproj` ให้ตรงกัน

### ตั้งค่า Branch Protection (แนะนำ)
ไปที่ **Settings → Branches → Add rule** สำหรับ `main`:
- ✅ Require a pull request before merging
- ✅ Require approvals: **1** (หรือมากกว่า)
- ✅ Require status checks: `Build · Tester Env`

---

## 3. App Distribute — Staging

**Workflow file:** `.github/workflows/3-deploy-staging.yml`

### Naming Convention
```
stg-v<MAJOR>.<MINOR>.<PATCH>-<SUFFIX>
# ตัวอย่าง:
stg-v1.1.0-rc1
stg-v1.2.3-beta2
```

### วิธี trigger
```bash
# สร้าง tag แล้ว push
git tag stg-v1.1.0-rc1
git push origin stg-v1.1.0-rc1
```
หรือไปที่ **Actions → 3 · Deploy · Staging → Run workflow** แล้วใส่ tag

### ขั้นตอนใน workflow
| Step | คำอธิบาย |
|------|---------|
| Prepare · Staging | อ่าน tag → print summary |
| CI/CD · Staging Env | `dotnet publish` Release + smoke test |
| Firebase (prod) · Distribute | Simulate upload ขึ้น Firebase App Distribution (prod project) |
| Test app · Notify Testers | Simulate ส่ง email แจ้ง tester group |

---

## 4. App Distribute — Production

**Workflow file:** `.github/workflows/4-deploy-production.yml`

### Naming Convention
```
prod-v<MAJOR>.<MINOR>.<PATCH>
# ตัวอย่าง:
prod-v1.0.0
prod-v1.1.0
```

### วิธี trigger
```bash
git tag prod-v1.1.0
git push origin prod-v1.1.0
```

### ขั้นตอนใน workflow
| Step | คำอธิบาย |
|------|---------|
| Prepare · Production | อ่าน tag → print summary |
| CI/CD · Build | `dotnet publish` Release + smoke test |
| Sign & Package | Simulate code signing + สร้าง release `.zip` |
| Store Review | Simulate ส่ง store review |
| Zip selection | Simulate เลือก build สำหรับ submit |
| Publish slot | Simulate กำหนด publish slot + สร้าง GitHub Release |

### GitHub Release
workflow จะสร้าง **GitHub Release** โดยอัตโนมัติ (ไม่ใช่ draft) พร้อม tag `prod-v*`

---

## 5. App Distribute — Sandbox

**Workflow file:** `.github/workflows/5-deploy-sandbox.yml`

### Naming Convention
```
sand-v<MAJOR>.<MINOR>.<PATCH>-<SUFFIX>
# ตัวอย่าง:
sand-v1.1.0-sandbox1
sand-v1.0.0-exp1
```

### วิธี trigger
```bash
git tag sand-v1.1.0-sandbox1
git push origin sand-v1.1.0-sandbox1
```

### ขั้นตอนใน workflow
| Step | คำอธิบาย |
|------|---------|
| Prepare · Sandbox | อ่าน tag → print summary |
| CI/CD · Build | `dotnet publish` Release + smoke test |
| CI/CD · Deploy | Simulate sandbox deployment |

---

## Hot Fix Flow

เมื่อ tester พบ bug ใน staging:

```bash
# สร้าง hotfix branch จาก main
git checkout main
git pull
git checkout -b feature/hotfix-issue-123

# แก้ bug
# ... แก้โค้ด ...

# เพิ่ม changeset สำหรับ patch bump
npx changeset   # เลือก patch
git add .
git commit -m "fix: hotfix issue 123"
git push origin feature/hotfix-issue-123

# เปิด PR → merge → tag ใหม่
git tag stg-v1.1.1-rc1
git push origin stg-v1.1.1-rc1
```

---

## สรุป Tag Convention ทั้งหมด

| Prefix | Environment | ตัวอย่าง |
|--------|-------------|---------|
| `feature/` | Dev (branch) | `feature/add-login` |
| `stg-v` | Staging | `stg-v1.1.0-rc1` |
| `prod-v` | Production | `prod-v1.1.0` |
| `sand-v` | Sandbox | `sand-v1.1.0-sandbox1` |

---

## ขั้นตอนเริ่มต้น (First-time Setup)

```bash
# 1. Clone repo
git clone https://github.com/<your-org>/dotnet-cicd-demo.git
cd dotnet-cicd-demo

# 2. Install Changesets CLI
npm install

# 3. ตรวจสอบว่า .NET 9 SDK ติดตั้งแล้ว
dotnet --version   # ควรเป็น 9.x.x

# 4. รัน app ใน local
cd src/DemoApp
dotnet run
```

### Secrets ที่ต้องตั้งใน GitHub (สำหรับ real project)
ไปที่ **Settings → Secrets and variables → Actions**:

| Secret | ใช้ใน | คำอธิบาย |
|--------|-------|---------|
| `FIREBASE_APP_ID` | Workflow 3, 5 | Firebase App ID สำหรับ App Distribution |
| `FIREBASE_TOKEN` | Workflow 3, 5 | Firebase CI token (`firebase login:ci`) |
| `STORE_CONNECT_KEY` | Workflow 4 | App Store Connect API key |
| `KEYSTORE_FILE` | Workflow 4 | Android Keystore (base64) |
| `KEYSTORE_PASSWORD` | Workflow 4 | Android Keystore password |

> ใน demo นี้ทุก step ที่ใช้ secrets เหล่านี้เป็นการ **simulate** ด้วย `echo` ทั้งสิ้น — ไม่มีการส่งข้อมูลจริง

---

## โครงสร้างไฟล์

```
dotnet-cicd-demo/
├── src/
│   ├── DemoApp.sln
│   └── DemoApp/
│       ├── DemoApp.csproj          ← <Version> ถูก patch โดย workflow 2
│       └── Program.cs              ← แสดง version + env ที่รัน
├── .changeset/
│   ├── config.json                 ← Changesets config
│   └── README.md                   ← วิธีใช้ changesets
├── .github/
│   └── workflows/
│       ├── 1-dev-ci.yml            ← Development process
│       ├── 2-code-quality-pr.yml   ← Code Quality + versioning
│       ├── 3-deploy-staging.yml    ← App Distribute: Staging
│       ├── 4-deploy-production.yml ← App Distribute: Production
│       └── 5-deploy-sandbox.yml    ← App Distribute: Sandbox
├── package.json                    ← Changesets CLI dependency
├── PIPELINE.md                     ← เอกสารนี้
└── .gitignore
```
