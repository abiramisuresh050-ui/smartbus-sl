# SmartBus SL: Setup Guide (Windows)

Step-by-step installation for Windows 10/11 (64-bit) with graphical installers, checks and troubleshooting. The short version is in the [README](README.md).

> **Tested status.** The application itself (API, simulator, live tracking, ticket scanning) and the `dotnet` / `npm` commands were verified on another operating system. The Windows installer clicks and tools below were written from the official installers' documentation and have **not** been run on Windows by the author. If a screen looks different, follow the installer's own prompts and tell the project owner so this guide can be fixed.

---

## 1. What you need

**Minimum, to see the web application working:** Git, the .NET SDK, Node.js and SQL Server. You can skip everything in section 8.

| Software | Version | Used for |
| :--- | :--- | :--- |
| Git | any recent | Getting the code |
| .NET SDK | **10.0.114 or newer** (x64) | Backend API |
| Node.js | **20 LTS or 22 LTS** (includes npm) | Frontend |
| SQL Server | **2022 Express** (free) | Database |
| Visual Studio Code | latest (recommended) | Editor and built-in terminal |

All software is free. Docker is not needed.

---

## 2. Install the software

### 2.1 Git

1. Download **Git for Windows** from [git-scm.com/download/win](https://git-scm.com/download/win) and double-click the installer.
2. Click **Next** through every page (the defaults are fine), then **Install** and **Finish**.

### 2.2 .NET SDK 10

Download the **SDK** (not "Runtime") from [dotnet.microsoft.com/download](https://dotnet.microsoft.com/download).

Choose the Windows **x64** installer (`.exe`), run it and click **Install**.

### 2.3 Node.js

Download the **LTS** version from [nodejs.org](https://nodejs.org/).

Run the Windows `.msi` and click **Next** through every page, then **Install**. Leave "Automatically install the necessary tools" unticked.

### 2.4 SQL Server (database)

**Install SQL Server on your computer**
1. Download **SQL Server 2022 Express** (free) from [microsoft.com/sql-server/sql-server-downloads](https://www.microsoft.com/sql-server/sql-server-downloads) and run it.
2. Choose **Basic**, click **Accept**, keep the install location and click **Install**. This takes several minutes.
3. When it finishes, the window shows a **connection string** and the server name, normally `localhost\SQLEXPRESS`. Close the window.
4. For the SQL-login (`sa`) option in section 4, choose **Custom** instead of Basic, pick **Mixed Mode** authentication when asked, and set an `sa` password. Write it down. The Basic install is enough if you use Windows login.

**Set or change the `sa` password later using SSMS (if you used Basic install)**

You only need this if you want to use `sa` login and did not choose **Custom > Mixed Mode** during installation. If you use Windows login (`Trusted_Connection=True` in section 4.2), you can skip this.

1. Download and install **SQL Server Management Studio (SSMS)** (free) from [learn.microsoft.com/sql/ssms/download-sql-server-management-studio-ssms](https://learn.microsoft.com/en-us/sql/ssms/download-sql-server-management-studio-ssms) (the SQL Server Express finish screen also has an **Install SSMS** button).
2. Open **SSMS** and connect to your server (`localhost\SQLEXPRESS`) using **Windows Authentication**.
3. **Enable Mixed Mode authentication:** in **Object Explorer** (left panel), right-click the top server node > **Properties** > **Security** > select **SQL Server and Windows Authentication mode** > click **OK**.
4. **Set the `sa` password and enable the login:** expand **Security** > **Logins**, right-click **`sa`** > **Properties**:
   - On the **General** page, enter and confirm a strong **Password** (write it down).
   - On the **Status** page, under **Login**, select **Enabled**, then click **OK**.
5. **Restart SQL Server** so the change takes effect: in **Object Explorer**, right-click the top server node > **Restart** (or restart **SQL Server (SQLEXPRESS)** in `services.msc`).

---

## 3. Check that everything installed

Open the **Start menu**, type **PowerShell** and open it (a **new** window, so it sees the new installs). Type each command and press Enter. Each must print a version, not an error.

```powershell
git --version              # git version 2.x
dotnet --version           # 10.0.114 or higher
node --version             # v20.x or v22.x
npm --version              # 10.x
```

Check SQL Server in the graphical way: press `Win + R`, type `services.msc`, press Enter, and find **SQL Server (SQLEXPRESS)**. Its **Status** must be **Running**. If not, right-click it and choose **Start**.

### If something fails

| Problem | Fix |
| :--- | :--- |
| `not recognized` | Close the window and open a new one. Restart the computer if it still fails. |
| `dotnet --version` is older than 10.0.114 | Install the newer SDK from section 2.2. |
| SQL Server not in the Services list | The install did not finish. Run the installer again. |

---

## 4. Get the code and set the database connection

### 4.1 Get the code (VS Code, no commands)

1. Open **Visual Studio Code** ([code.visualstudio.com](https://code.visualstudio.com/)).
2. Click the **Source Control** icon on the left, then **Clone Repository**. Paste the repository address, pick a folder and click **Open** when it finishes.
3. Open the built-in terminal with **Terminal > New Terminal** (menu bar). All later commands run there, from the project folder.

(Command-line alternative: `git clone <repository-url> smartbus-sl` then `cd smartbus-sl`.)

### 4.2 Tell the API where the database is

The API reads the database location from the setting `ConnectionStrings__DefaultConnection`. It does **not** read the `.env` file. If you set nothing it uses a built-in default (`sa` / `StrongPass123!` on `localhost,1433`) that will not match a normal Windows install, so set it. Do **not** edit `appsettings.json`: it is tracked by git.

**Set it once, permanently, with the graphical dialog**
1. Press the Windows key, type **environment variables** and open **Edit environment variables for your account**.
2. Under **User variables** click **New**.
3. **Variable name:** `ConnectionStrings__DefaultConnection` (two underscores).
4. **Variable value:** one of these, depending on your install, then **OK** twice:
   - Windows login, no password (Basic install): `Server=localhost\SQLEXPRESS;Database=SmartBusDb;Trusted_Connection=True;TrustServerCertificate=True;`
   - `sa` login (Custom install or SSMS): `Server=localhost\SQLEXPRESS;Database=SmartBusDb;User Id=sa;Password=<your password>;TrustServerCertificate=True;`
   
   Replace `<your password>` with your own.
5. **Close and reopen** VS Code (and its terminal) so it picks the setting up.

(Command alternative for the current PowerShell window only: `$env:ConnectionStrings__DefaultConnection = "<value>"`.)

The API creates the `SmartBusDb` database and all its tables the first time it starts, and adds demo data (Colombo route 750 and the demo accounts). You do not create anything by hand.

---

## 5. Run the application

Use two terminals in VS Code (the **+** button in the terminal panel opens a second one).

**Terminal 1: backend API**

```powershell
cd backend/SmartBus.API
dotnet run --launch-profile http
```

Wait for `Now listening on: http://localhost:5000`. The first start takes longer (it builds and creates the database). Windows may show a firewall prompt: click **Allow access**.

**Terminal 2: frontend**

```powershell
cd frontend
npm install
npm run dev
```

The web app is at **http://localhost:3000**. The API is at http://localhost:5000 and its documentation at http://localhost:5000/swagger.

**Stop:** click in each terminal and press `Ctrl + C`.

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

Install PyTorch **before** the other packages. If a download times out, add `--timeout 120 --retries 10`.

### 8.2 Crowd counting with a mock camera (no phone needed)

Start the API first. Then, with the virtual environment active, from `ai-engine` (PowerShell):

```powershell
$env:API_KEY = "smartbus-dev-edge-key-change-me"
python crowd-analysis/main.py --source mock --headless
```

`API_KEY` must equal the backend's `EdgeDevices:ApiKey` (the value above is the development one). Without it every upload returns `401`. Occupancy for `BUS-750-01` then updates on the admin Live Tracking page.

### 8.3 Phone camera and GPS (IP Webcam)

**IP Webcam** is a free Android app that turns a phone into a network camera and GPS/sensor source. (It is Android only; iPhones cannot run it.)

1. **Download:** on the phone, open the **Google Play Store**, search **IP Webcam** by Pavel Khlebovich and tap **Install**.
2. **Same network:** connect the phone and the computer to the **same Wi-Fi network**. Guest Wi-Fi or "client isolation" blocks this.
3. **Start:** open the app, scroll to the bottom and tap **Start server**. The screen shows an address such as `http://192.168.1.50:8080`.
4. **Test before using it:** open that address in the computer's browser. You should see the IP Webcam page with live video. `http://192.168.1.50:8080/sensors.json` should show JSON with GPS and battery values (GPS needs a location fix, so test near a window or outdoors). Use your own address, not this example.
5. **Run the pipeline** (from `ai-engine`, virtual environment active, API running, PowerShell):

   ```powershell
   $env:API_KEY = "smartbus-dev-edge-key-change-me"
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
| API logs "Database not reachable yet" and then an error | SQL Server is not running, or the connection setting is wrong | Start the service in `services.msc` (section 3). Check the server name (`localhost\SQLEXPRESS`), the password, and that you restarted VS Code after setting the variable. |
| `Login failed for user 'sa'` | Wrong `sa` password, `sa` login is disabled, or Mixed Mode was not enabled | Fix the password in the setting, or enable Mixed Mode and the `sa` login in SSMS (section 2.4) and restart SQL Server. |
| Error mentioning `Ticketing:HmacSecret` at start | Started without the Development environment | Use `dotnet run --launch-profile http` (sets Development). |
| `address already in use` (port 5000 or 3000) | Another program or an old copy is running | Open **Task Manager** and end old `dotnet` or `node` processes, or run `netstat -ano \| findstr :5000`. |
| Frontend loads but every call fails or shows a network error | API is not running on port 5000 | Start the API (section 5). The frontend proxies `/api` to `localhost:5000`. |
| Admin login says invalid credentials | Mistyped credentials, or the admin was changed in the database | Use the table in section 6 (the username is `admin`, not an email). |
| Map shows no moving buses | The simulator is stopped | Start it on the admin Live Tracking page. |
| Validator says `INVALID_QR` for a real ticket | Code was edited, or came from another system with a different `Ticketing:HmacSecret` | Copy the payload again with **Copy Payload** from the same running app. |
| Edge script gets `401 Unauthorized` | `API_KEY` missing or different from the backend's | Set `API_KEY` to the backend's `EdgeDevices:ApiKey` (section 8.2). |
| IP Webcam address does not open in the browser | Different networks, or the phone server is not started | Same Wi-Fi, no guest network, press **Start server** again, and use the exact address the app shows. |
| `pip` downloads gigabytes | PyTorch came from the default index | Install PyTorch first from the CPU index (section 8.1). |
| `npm install` fails | Node is too old | Install Node 20 or 22 LTS (section 2.3). |

If something is not covered here, read the API terminal output first; database and configuration errors are printed there.
