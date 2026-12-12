# SmartBus SL: Setup Guide (Windows and macOS)

Step-by-step installation with the graphical installers, checks and troubleshooting. The short version is in the [README](README.md).

**Every block is labelled with the operating system it is for.**

| Label | Meaning |
| :--- | :--- |
| **Windows** | Windows 10/11 (64-bit). Uses installers and Windows tools; a few commands run in PowerShell. |
| **macOS** | macOS 13 or newer. Uses installers and the Terminal app. |
| **Both** | Same on Windows and macOS. |

> **Tested status.** The application itself (API, simulator, live tracking, ticket scanning) and the `dotnet` / `npm` commands were verified on another operating system. The installer clicks, Windows tools and macOS steps below were written from the official installers' documentation and have **not** been run on Windows or macOS by the author. If a screen looks different, follow the installer's own prompts and tell the project owner so this guide can be fixed.

---

## 1. What you need

**Minimum, to see the web application working:** Git, the .NET SDK, Node.js and SQL Server. You can skip everything in section 8.

| Software | Version | Used for |
| :--- | :--- | :--- |
| Git | any recent | Getting the code |
| .NET SDK | **10.0.114 or newer** (x64 on Windows; Arm64 on Apple-silicon Macs, x64 on Intel Macs) | Backend API |
| Node.js | **20 LTS or 22 LTS** (includes npm) | Frontend |
| SQL Server | **2022 Express or Developer** (free) | Database |
| Visual Studio Code | latest (recommended) | Editor and built-in terminal |

All software is free. Docker is not needed.

**SQL Server and macOS:** SQL Server does not run natively on macOS. A Mac user keeps the database on a **Windows computer** and connects to it over the network (section 2.4 and 4). If you only have a Mac, ask the project owner for a shared database.

---

## 2. Install the software

### 2.1 Git

**Windows**
1. Download **Git for Windows** from [git-scm.com/download/win](https://git-scm.com/download/win) and double-click the installer.
2. Click **Next** through every page (the defaults are fine), then **Install** and **Finish**.

**macOS**
1. Open **Terminal** (Spotlight: press `Cmd + Space`, type *Terminal*).
2. Type `git --version` and press Enter. If Git is missing, macOS opens a window offering the **Command Line Developer Tools**. Click **Install**, accept the licence and wait for it to finish.

### 2.2 .NET SDK 10

Download the **SDK** (not "Runtime") from [dotnet.microsoft.com/download](https://dotnet.microsoft.com/download).

**Windows:** choose the **x64** installer (`.exe`), run it and click **Install**.

**macOS:** choose the `.pkg` for your Mac: **Arm64** for Apple silicon (M1 and later), **x64** for Intel (Apple menu > About This Mac shows which). Open the file and click **Continue** through the pages, then **Install**.

### 2.3 Node.js

Download the **LTS** version from [nodejs.org](https://nodejs.org/).

**Windows:** run the `.msi` and click **Next** through every page, then **Install**. Leave "Automatically install the necessary tools" unticked.

**macOS:** open the `.pkg`, click **Continue** through the pages, then **Install**.

### 2.4 SQL Server (database)

**Windows: install it on your computer**
1. Download **SQL Server 2022 Express** (free) from [microsoft.com/sql-server/sql-server-downloads](https://www.microsoft.com/sql-server/sql-server-downloads) and run it.
2. Choose **Basic**, click **Accept**, keep the install location and click **Install**. This takes several minutes.
3. When it finishes, the window shows a **connection string** and the server name, normally `localhost\SQLEXPRESS`. Close the window. (If you pick the **Developer** edition the server name is just `localhost`.)
4. For the SQL-login (`sa`) option in section 4, choose **Custom** instead of Basic, pick **Mixed Mode** authentication when asked, and set an `sa` password. Write it down. The Basic install is enough if you use Windows login.

**macOS: use SQL Server on a Windows computer**

On the Windows computer that holds the database (once):
1. Install SQL Server as above, with **Custom** > **Mixed Mode** and an `sa` password.
2. Open **SQL Server Configuration Manager** (Start menu). Go to **SQL Server Network Configuration** > **Protocols for SQLEXPRESS**, right-click **TCP/IP** and choose **Enable**.
3. Double-click **TCP/IP**, open the **IP Addresses** tab, scroll to **IPAll**, clear **TCP Dynamic Ports** (leave it empty) and set **TCP Port** to `1433`. Click **OK**.
4. Go to **SQL Server Services**, right-click **SQL Server (SQLEXPRESS)** and choose **Restart**.
5. Allow the port through the firewall: Start menu > **Windows Defender Firewall with Advanced Security** > **Inbound Rules** > **New Rule** > **Port** > TCP `1433` > **Allow the connection** > finish.
6. Find that computer's address: open **Settings** > **Network & internet** > your Wi-Fi/Ethernet > **Properties** and note the **IPv4 address** (for example `192.168.1.20`). The Mac must be on the same network.

---

## 3. Check that everything installed

### Windows

Open the **Start menu**, type **PowerShell** and open it (a **new** window, so it sees the new installs). Type each command and press Enter. Each must print a version, not an error.

```powershell
git --version              # git version 2.x
dotnet --version           # 10.0.114 or higher
node --version             # v20.x or v22.x
npm --version              # 10.x
```

Check SQL Server in the graphical way: press `Win + R`, type `services.msc`, press Enter, and find **SQL Server (SQLEXPRESS)**. Its **Status** must be **Running**. If not, right-click it and choose **Start**. (For the Developer edition the name is **SQL Server (MSSQLSERVER)**.)

### macOS

Open **Terminal** (a new window):

```bash
git --version              # git version 2.x
dotnet --version           # 10.0.114 or higher
node --version             # v20.x or v22.x
npm --version              # 10.x
```

To check the Windows database computer is reachable from the Mac (replace the address with yours; it should say the connection succeeded):

```bash
nc -vz 192.168.1.20 1433
```

### If something fails

| Problem | Fix |
| :--- | :--- |
| `not recognized` (Windows) or `command not found` (macOS) | Close the window and open a new one. On Windows, restart the computer if it still fails. |
| `dotnet --version` is older than 10.0.114 | Install the newer SDK from section 2.2. |
| Windows: SQL Server not in the Services list | The install did not finish. Run the installer again. |
| macOS: `nc` says *refused* or times out | The Windows computer's SQL Server is stopped, TCP/IP or port 1433 is not set (section 2.4), the firewall blocks it, or the computers are on different networks. |

---

## 4. Get the code and set the database connection

### 4.1 Get the code (VS Code, no commands)

1. Open **Visual Studio Code** ([code.visualstudio.com](https://code.visualstudio.com/)).
2. Click the **Source Control** icon on the left, then **Clone Repository**. Paste the repository address, pick a folder and click **Open** when it finishes.
3. Open the built-in terminal with **Terminal > New Terminal** (menu bar). All later commands run there, from the project folder.

(Command-line alternative, **Both**: `git clone <repository-url> smartbus-sl` then `cd smartbus-sl`.)

### 4.2 Tell the API where the database is

The API reads the database location from the setting `ConnectionStrings__DefaultConnection`. It does **not** read the `.env` file. If you set nothing it uses a built-in default (`sa` / `StrongPass123!` on `localhost,1433`) that will not match a normal Windows install, so set it. Do **not** edit `appsettings.json`: it is tracked by git.

**Windows: set it once, permanently, with the graphical dialog**
1. Press the Windows key, type **environment variables** and open **Edit environment variables for your account**.
2. Under **User variables** click **New**.
3. **Variable name:** `ConnectionStrings__DefaultConnection` (two underscores).
4. **Variable value:** one of these, depending on your install, then **OK** twice:
   - Windows login, no password (Basic install): `Server=localhost\SQLEXPRESS;Database=SmartBusDb;Trusted_Connection=True;TrustServerCertificate=True;`
   - `sa` login (Custom install): `Server=localhost\SQLEXPRESS;Database=SmartBusDb;User Id=sa;Password=<your password>;TrustServerCertificate=True;`
   
   Use `Server=localhost;` instead of `localhost\SQLEXPRESS` for the Developer edition, and replace `<your password>` with your own.
5. **Close and reopen** VS Code (and its terminal) so it picks the setting up.

(Command alternative for the current PowerShell window only: `$env:ConnectionStrings__DefaultConnection = "<value>"`.)

**macOS**

In the VS Code terminal, before starting the API, run (replace the address and password with the Windows database computer's):

```bash
export ConnectionStrings__DefaultConnection="Server=192.168.1.20,1433;Database=SmartBusDb;User Id=sa;Password=<your password>;TrustServerCertificate=True;"
```

This lasts for that terminal only. To make it permanent, add the same line to the file `~/.zshrc` (Finder: press `Cmd + Shift + .` to show hidden files, open `.zshrc` in a text editor, paste the line, save) and open a new terminal.

The API creates the `SmartBusDb` database and all its tables the first time it starts, and adds demo data (Colombo route 750 and the demo accounts). You do not create anything by hand.

---

## 5. Run the application

Use two terminals in VS Code (the **+** button in the terminal panel opens a second one).

**Both: terminal 1, backend API**

```bash
cd backend/SmartBus.API
dotnet run --launch-profile http
```

Wait for `Now listening on: http://localhost:5000`. The first start takes longer (it builds and creates the database). Windows may show a firewall prompt: click **Allow access**.

**Both: terminal 2, frontend**

```bash
cd frontend
npm install
npm run dev
```

The web app is at **http://localhost:3000**. The API is at http://localhost:5000 and its documentation at http://localhost:5000/swagger.

**Stop:** click in each terminal and press `Ctrl + C` (on macOS also `Ctrl + C`, not `Cmd`).

---

## 6. Verify that it works

Do these in order. Stop at the first one that fails and see section 9.

1. **API is up.** Open http://localhost:5000/api/admin/status in a browser. Expected: `"status":"Healthy"`.
2. **Swagger opens.** http://localhost:5000/swagger shows the endpoint list.
3. **Log in.** Open http://localhost:3000/admin/login and sign in with the admin account below. You should reach the dashboard.
4. **See a moving bus.** In the admin portal open **Live Tracking** and start the fleet simulator (3-second interval, scenario Normal). Buses appear on the map and move. Stop it afterwards.
5. **Passenger side.** Log in as the passenger, search a journey on the dashboard, and open a bus on the live map. ETAs are labelled "model ETA" (route 654) or "timetable ETA".
6. **Ticket scan.** As the passenger, top up the wallet and buy a ticket. Open it and press **Copy Payload**. Log in as the driver (use a private/incognito window so you stay logged in as the passenger in the other one), open the QR validator, paste the payload and press **Scan & Validate**. Expected: *Welcome Aboard* / `VALID_TICKET`. Scanning it again returns `ALREADY_USED`.

### Demo accounts

| Role | Login | Password | Login page |
| :--- | :--- | :--- | :--- |
| Admin | `admin` | `Admin@1234!` | /admin/login |
| Driver | `kamal.silva@smartbus.lk` or `nimal.fernando@smartbus.lk` | `Driver@123` | /driver/login |
| Passenger | `abiramisuresh050@gmail.com` | `Passenger@123` | /passenger/login |

These are demo values from the seeder. Change them before any real use.

---

## 7. Extra data (optional)

- **Jaffna routes (750, 769, 782):** in the terminal, `cd backend/SmartBus.API`, then `dotnet run -- seed-routes` (add `--dry-run` to preview first). Stop the running API first, or use a third terminal with the same connection setting. Needs nothing else installed.
- **Kandy route 654:** needs Python and the ODBC driver; see [database/README.md](database/README.md).

---

## 8. Optional components

None of these is needed for sections 5 and 6.

### 8.1 Python environment (needed for 8.2, 8.3 and the ETA scripts)

Python **3.12** is used for the pinned packages (CPU only; no GPU needed).

**Windows**
1. Download **Python 3.12** from [python.org/downloads](https://www.python.org/downloads/windows/), run the installer, **tick "Add python.exe to PATH"** at the bottom of the first page, then click **Install Now**.
2. Download the model file `yolov8n.pt` from [this link](https://github.com/ultralytics/assets/releases/download/v8.3.0/yolov8n.pt) with your browser and put it in the folder `ai-engine\models\`.
3. In a new PowerShell window in the project folder:

```powershell
py -3.12 --version                       # Python 3.12.x
cd ai-engine
py -3.12 -m venv venv
venv\Scripts\Activate.ps1
pip install torch torchvision --index-url https://download.pytorch.org/whl/cpu
pip install -r requirements.txt
python -c "import cv2, ultralytics, torch; print('ok')"
```

If PowerShell refuses the activate script, run `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned` once and try again. The `requirements.txt` versions are pinned for Python 3.12 on Linux; on Windows a package may need a slightly different version.

**macOS**
1. Download the **Python 3.12** `.pkg` from [python.org/downloads/macos](https://www.python.org/downloads/macos/) and install it.
2. Download `yolov8n.pt` from the link above and put it in `ai-engine/models/`.
3. In Terminal in the project folder:

```bash
python3 --version                        # Python 3.12.x
cd ai-engine
python3 -m venv venv
source venv/bin/activate
pip install torch torchvision
pip install -r requirements.txt
python -c "import cv2, ultralytics, torch; print('ok')"
```

Some pinned versions may need adjusting on macOS.

Install PyTorch **before** the other packages. If a download times out, add `--timeout 120 --retries 10`.

### 8.2 Crowd counting with a mock camera (no phone needed)

Start the API first. Then, with the virtual environment active, from `ai-engine`:

**Windows (PowerShell)**
```powershell
$env:API_KEY = "smartbus-dev-edge-key-change-me"
python crowd-analysis/main.py --source mock --headless
```

**macOS (Terminal)**
```bash
export API_KEY="smartbus-dev-edge-key-change-me"
python crowd-analysis/main.py --source mock --headless
```

`API_KEY` must equal the backend's `EdgeDevices:ApiKey` (the value above is the development one). Without it every upload returns `401`. Occupancy for `BUS-750-01` then updates on the admin Live Tracking page.

### 8.3 Phone camera and GPS (IP Webcam)

**IP Webcam** is a free Android app that turns a phone into a network camera and GPS/sensor source. (It is Android only; iPhones cannot run it.)

1. **Download:** on the phone, open the **Google Play Store**, search **IP Webcam** by Pavel Khlebovich and tap **Install**.
2. **Same network:** connect the phone and the computer to the **same Wi-Fi network**. Guest Wi-Fi or "client isolation" blocks this.
3. **Start:** open the app, scroll to the bottom and tap **Start server**. The screen shows an address such as `http://192.168.1.50:8080`.
4. **Test before using it:** open that address in the computer's browser. You should see the IP Webcam page with live video. `http://192.168.1.50:8080/sensors.json` should show JSON with GPS and battery values (GPS needs a location fix, so test near a window or outdoors). Use your own address, not this example.
5. **Run the pipeline** (from `ai-engine`, virtual environment active, API running):

   **Windows (PowerShell)**
   ```powershell
   $env:API_KEY = "smartbus-dev-edge-key-change-me"
   python crowd-analysis/main.py --ip-webcam http://192.168.1.50:8080 --bus-id BUS-750-01 --headless
   ```
   **macOS (Terminal)**
   ```bash
   export API_KEY="smartbus-dev-edge-key-change-me"
   python crowd-analysis/main.py --ip-webcam http://192.168.1.50:8080 --bus-id BUS-750-01 --headless
   ```

   The video feed is used for counting people crossing the doorway line, and `/sensors.json` supplies GPS, speed, battery and light.

Keep the phone plugged in and the screen on. All options: [ai-engine/README.md](ai-engine/README.md).

### 8.4 GPS replay (a fake bus along route 750)

With the API running and `API_KEY` set as in 8.2, from the project folder: `python simulation/gps/replay_gps.py`

The admin simulator (step 4 in section 6) does the same job from inside the app and needs no Python.

### 8.5 ETA model reproduction

Needs private Kandy data files and Python. The trained table is already in the repository, so this is only for retraining. See [ai-engine/README.md](ai-engine/README.md).

### 8.6 `dotnet-ef` (only to apply migrations by hand)

```bash
dotnet tool install --global dotnet-ef
cd backend
dotnet ef database update --project SmartBus.Infrastructure --startup-project SmartBus.API
```

The API already applies migrations when it starts.

---

## 9. Troubleshooting

| Symptom | Likely cause | Fix |
| :--- | :--- | :--- |
| API logs "Database not reachable yet" and then an error | SQL Server is not running, or the connection setting is wrong | Windows: start the service in `services.msc` (section 3). Check the server name (`localhost\SQLEXPRESS` vs `localhost`), the password, and that you restarted VS Code after setting the variable. macOS: check the Windows computer's address and the `nc -vz` test in section 3. |
| `Login failed for user 'sa'` | Wrong `sa` password, or Mixed Mode was not enabled | Fix the password in the setting. Mixed Mode is chosen in a **Custom** install (section 2.4). |
| Error mentioning `Ticketing:HmacSecret` at start | Started without the Development environment | Use `dotnet run --launch-profile http` (sets Development). |
| `address already in use` (port 5000 or 3000) | Another program or an old copy is running | Windows: open **Task Manager** and end old `dotnet` or `node` processes, or run `netstat -ano \| findstr :5000`. macOS: `lsof -i :5000`. |
| **macOS only:** port 5000 is already in use and nothing of yours is running | macOS **AirPlay Receiver** uses port 5000 | System Settings > General > AirDrop & Handoff > turn **AirPlay Receiver** off, then restart the API. |
| Frontend loads but every call fails or shows a network error | API is not running on port 5000 | Start the API (section 5). The frontend proxies `/api` to `localhost:5000`. |
| Admin login says invalid credentials | Mistyped credentials, or the admin was changed in the database | Use the table in section 6 (the username is `admin`, not an email). |
| Map shows no moving buses | The simulator is stopped | Start it on the admin Live Tracking page. |
| Validator says `INVALID_QR` for a real ticket | Code was edited, or came from another system with a different `Ticketing:HmacSecret` | Copy the payload again with **Copy Payload** from the same running app. |
| Edge script gets `401 Unauthorized` | `API_KEY` missing or different from the backend's | Set `API_KEY` to the backend's `EdgeDevices:ApiKey` (section 8.2). |
| IP Webcam address does not open in the browser | Different networks, or the phone server is not started | Same Wi-Fi, no guest network, press **Start server** again, and use the exact address the app shows. |
| `pip` downloads gigabytes | PyTorch came from the default index | Install PyTorch first from the CPU index (section 8.1). |
| `npm install` fails | Node is too old | Install Node 20 or 22 LTS (section 2.3). |

If something is not covered here, read the API terminal output first; database and configuration errors are printed there.
