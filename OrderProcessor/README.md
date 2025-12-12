# High-Performance Order Processor

A robust .NET Worker Service that monitors a directory for incoming JSON order files, validates them, and persists them to a SQLite database. Designed for high volume, resiliency, and correctness.

## 🚀 Build and Run

### Prerequisites
- .NET 8.0 SDK or later

### Running the Service
1. Navigate to the service directory:
   ```bash
   cd OrderProcessor/OrderProcessor.Service
   ```
2. Run the application:
   ```bash
   dotnet run
   ```
   The service will start monitoring `./IncomingOrders` (created automatically).
   The SQLite database will be created at `%LocalAppData%/orders.db` (e.g., `C:\Users\YourUser\AppData\Local\orders.db`).

### Running the Generator Tool
1. Navigate to the generator directory:
   ```bash
   cd OrderProcessor/OrderProcessor.Generator
   ```
2. Generate 10 sample files:
   ```bash
   dotnet run -- --count 10
   ```
3. Generate 1000 files with 1ms delay (Burst test):
   ```bash
   dotnet run -- --count 1000 --delay 1
   ```
4. Generate invalid/corrupt data:
   ```bash
   dotnet run -- --count 50 --invalid --corrupt
   ```
5. Simulate locked files (Resiliency test):
   ```bash
   dotnet run -- --count 5 --lock 2000
   ```
   (Locks each file for 2 seconds during creation).

## 🏗 Architecture & Design

The solution follows a **Producer-Consumer** pattern to decouple file detection from processing:

1.  **FileWatcherService (Producer)**:
    -   Wraps `FileSystemWatcher`.
    -   Detects `Created` and `Renamed` events.
    -   Pushes file paths into an in-memory `OrderQueue` (Channel).
    -   *Why?* `FileSystemWatcher` buffer can overflow under high load. Offloading events quickly to a queue prevents missing events.

2.  **OrderProcessorWorker (Consumer)**:
    -   Reads from `OrderQueue`.
    -   Implements **Retry Policies** for locked files. If a file is in use, it waits and retries (Exponential Backoff) up to 5 times.
    -   Calls `OrderLogic` for actual processing.

3.  **OrderLogic**:
    -   **Parsing**: Deserializes JSON. Handles corruption (saves to `InvalidOrders`).
    -   **Validation**: Checks constraints (Amount > 0, Name exists).
    -   **Idempotency**: Checks DB for existing `OrderId`.
    -   **Persistence**: Saves to SQLite.

### Idempotency
Idempotency is handled at the **Data Layer** and **Business Logic Layer**.
-   **Logic Check**: `OrderLogic` queries the DB for `OrderId` before insertion.
-   **DB Constraint**: The `Order` table has a Unique Index on `OrderId`. Even if a race condition occurs, the DB will reject the duplicate.

### Resiliency
-   **Locked Files**: Handled by `OrderProcessorWorker` using a retry loop.
-   **Corrupted Data**: `System.Text.Json` exceptions are caught, and the raw content is saved to `InvalidOrders` table for auditing.
-   **Crash Recovery**: The use of a persistent DB means if the service stops, processed state is saved. (Note: Queued in-memory files are lost on crash; for higher durability, a persistent queue like RabbitMQ is recommended).

## 🧪 Testing Scenarios

1.  **Valid Order**:
    -   Run `dotnet run -- --count 1`.
    -   Result: File disappears from queue (processed), appears in `Orders` DB table.

2.  **Invalid Order**:
    -   Run `dotnet run -- --count 1 --invalid`.
    -   Result: Saved to `InvalidOrders` with reason "Negative TotalAmount" or similar.

3.  **Corrupted JSON**:
    -   Run `dotnet run -- --count 1 --corrupt`.
    -   Result: Saved to `InvalidOrders` with reason "Corrupted JSON".

4.  **High Volume (Burst)**:
    -   Run `dotnet run -- --count 500 --delay 0`.
    -   Result: Service processes all files without crashing.

5.  **Locked Files**:
    -   Run `dotnet run -- --count 5 --lock 3000`.
    -   Result: Service logs "File locked... Retrying" and eventually processes successfully.

## 🛠 Installation as Windows Service

1.  Publish the application:
    ```bash
    dotnet publish OrderProcessor/OrderProcessor.Service -c Release -o ./publish
    ```
2.  Open PowerShell as Administrator.
3.  Create the service:
    ```powershell
    sc.exe create "OrderProcessorService" binpath= "C:\path\to\publish\OrderProcessor.Service.exe"
    ```
4.  Start the service:
    ```powershell
    sc.exe start "OrderProcessorService"
    ```

## 🔮 Future Improvements
-   **Message Broker**: Replace in-memory `Channel` with RabbitMQ or Azure Service Bus to make the queue durable effectively allowing the service to restart without losing pending file events.
-   **Dead Letter Queue**: Move files that fail processing permanently to a "Failed" folder.
