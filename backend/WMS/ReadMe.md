### SwiftTrack WMS – Maintenance & Inspection API Testing

#### 1. Configuration

**Base URL:**

```text
https://localhost:7116
```

For API Gateway testing, use:

```text
https://localhost:7242/api/wms
```

All endpoints below use the direct WMS base URL unless otherwise specified.

---

#### 2. Equipment Unit

##### Get equipment unit by ID

**GET**
```http
/api/equipment-units/{id}
```

Example:
```http
/api/equipment-units/1
```

Use this endpoint to verify the current equipment status.

##### Equipment status values

| Value | Status |
|---|---|
| 0 | Available |
| 1 | Reserved |
| 2 | Rented |
| 3 | UnderInspection |
| 4 | Maintenance |
| 5 | Retired |

---

### 3. Maintenance Records API

#### 3.1 Get all maintenance records

**GET**
```http
/api/maintenance-records
```

#### 3.2 Get maintenance record by ID

**GET**
```http
/api/maintenance-records/{id}
```

#### 3.3 Create maintenance record

**POST**
```http
/api/maintenance-records
```

Request body:

```json
{
  "equipmentUnitId": 1,
  "maintenanceType": "Cleaning",
  "description": "Camera sensor cleaning and general servicing",
  "startDate": "2026-12-14T09:00:00Z",
  "cost": 2500,
  "notes": "Routine maintenance"
}
```

Expected result:
- Maintenance record is created.
- Maintenance record status becomes `InProgress`.
- Equipment unit status becomes `Maintenance` (4).

#### 3.4 Update / Complete maintenance record

**PUT**
```http
/api/maintenance-records/{id}
```

Use the ID returned when creating the maintenance record.

Request body:

```json
{
  "equipmentUnitId": 1,
  "maintenanceType": "Cleaning",
  "description": "Camera sensor cleaning and general servicing",
  "startDate": "2026-12-14T09:00:00Z",
  "completionDate": "2026-12-14T12:00:00Z",
  "cost": 2500,
  "notes": "Maintenance completed successfully"
}
```

Expected result:
- Maintenance record status becomes `Completed`.
- Equipment unit status becomes `UnderInspection` (3).

#### 3.5 Cancel maintenance record

**DELETE**
```http
/api/maintenance-records/{id}
```

This performs a soft cancellation rather than physically deleting the maintenance record.

#### 3.6 Get maintenance history for an equipment unit

**GET**
```http
/api/maintenance-records/equipment-unit/{equipmentUnitId}
```

Example:
```http
/api/maintenance-records/equipment-unit/1
```

---

### 4. Inspection Records API

#### 4.1 Get all inspection records

**GET**
```http
/api/inspection-records
```

#### 4.2 Get inspection record by ID

**GET**
```http
/api/inspection-records/{id}
```

#### 4.3 Create inspection record

**POST**
```http
/api/inspection-records
```

Request body – Passed:

```json
{
  "equipmentUnitId": 1,
  "inspectionType": "Post-Maintenance",
  "result": "Passed",
  "description": "Camera sensor and autofocus tested successfully.",
  "notes": "Equipment is ready for rental."
}
```

Request body – Failed:

```json
{
  "equipmentUnitId": 1,
  "inspectionType": "Post-Maintenance",
  "result": "Failed",
  "description": "Autofocus system is not functioning correctly.",
  "notes": "Requires additional repair."
}
```

Valid results:
- `Passed`
- `Failed`

Expected status changes:
- Passed → Available (0)
- Failed → Maintenance (4)

#### 4.4 Get inspection history by equipment unit

**GET**
```http
/api/inspection-records/equipment-unit/{equipmentUnitId}
```

Example:
```http
/api/inspection-records/equipment-unit/1
```

Returns inspection records in newest-first order.

---

### 5. Complete Passed Inspection Workflow

This workflow tests whether equipment can return to rental availability after successful maintenance.

##### Step 1 – Create maintenance

**POST** `/api/maintenance-records`

```json
{
  "equipmentUnitId": 1,
  "maintenanceType": "Cleaning",
  "description": "Camera sensor cleaning.",
  "startDate": "2026-12-14T09:00:00Z",
  "cost": 2500,
  "notes": "Routine maintenance."
}
```

Expected:
- Maintenance record: `InProgress`
- Equipment unit: `Maintenance (4)`

##### Step 2 – Complete maintenance

**PUT** `/api/maintenance-records/{maintenanceId}`

```json
{
  "equipmentUnitId": 1,
  "maintenanceType": "Cleaning",
  "description": "Camera sensor cleaning.",
  "startDate": "2026-12-14T09:00:00Z",
  "completionDate": "2026-12-14T12:00:00Z",
  "cost": 2500,
  "notes": "Maintenance completed."
}
```

Expected:
- Maintenance record: `Completed`
- Equipment unit: `UnderInspection (3)`

##### Step 3 – Create Passed inspection

**POST** `/api/inspection-records`

```json
{
  "equipmentUnitId": 1,
  "inspectionType": "Post-Maintenance",
  "result": "Passed",
  "description": "Camera sensor and autofocus tested successfully.",
  "notes": "Ready for rental."
}
```

Expected:
- Inspection record: `Passed`
- Equipment unit: `Available (0)`

##### Step 4 – Verify equipment status

**GET** `/api/equipment-units/1`

Expected:
```json
{
  "id": 1,
  "assetTag": "CAM-001",
  "status": 0
}
```

##### Step 5 – Verify inspection history

**GET** `/api/inspection-records/equipment-unit/1`

Expected: The new Passed inspection should appear in the history.

---

### 6. Complete Failed Inspection Workflow

This workflow tests whether equipment is returned to maintenance when it fails inspection.

##### Step 1 – Create another maintenance record

**POST** `/api/maintenance-records`

```json
{
  "equipmentUnitId": 1,
  "maintenanceType": "Autofocus Repair",
  "description": "Investigate autofocus performance.",
  "startDate": "2026-12-14T09:00:00Z",
  "cost": 3500,
  "notes": "Testing failed inspection workflow."
}
```

Expected:
- Maintenance record: `InProgress`
- Equipment unit: `Maintenance (4)`

##### Step 2 – Complete maintenance

**PUT** `/api/maintenance-records/{maintenanceId}`

```json
{
  "equipmentUnitId": 1,
  "maintenanceType": "Autofocus Repair",
  "description": "Investigate autofocus performance.",
  "startDate": "2026-12-14T09:00:00Z",
  "completionDate": "2026-12-14T12:00:00Z",
  "cost": 3500,
  "notes": "Repair completed; requires inspection."
}
```

Expected:
- Maintenance record: `Completed`
- Equipment unit: `UnderInspection (3)`

##### Step 3 – Create Failed inspection

**POST** `/api/inspection-records`

```json
{
  "equipmentUnitId": 1,
  "inspectionType": "Post-Maintenance",
  "result": "Failed",
  "description": "Autofocus system is still not functioning correctly.",
  "notes": "Requires additional repair."
}
```

Expected:
- Inspection record: `Failed`
- Equipment unit: `Maintenance (4)`

##### Step 4 – Verify equipment status

**GET** `/api/equipment-units/1`

Expected:
```json
{
  "id": 1,
  "assetTag": "CAM-001",
  "status": 4
}
```

##### Step 5 – Verify inspection history

**GET** `/api/inspection-records/equipment-unit/1`

Expected: Both Passed and Failed inspection records should appear.

---

### 7. Expected Equipment Lifecycle

```text
       Available (0)
             |
             v
       Maintenance (4)
             |
             v
       Maintenance Completed
             |
             v
     UnderInspection (3)
             |
        Inspection
          /     \
         /       \
      Passed     Failed
        |           |
        v           v
   Available    Maintenance
      (0)           (4)
```

---

### 8. Important Validation Tests

| Test | Expected result |
|---|---|
| Create maintenance for a valid unit | Success |
| Create maintenance for nonexistent unit | Bad Request |
| Complete maintenance | Success |
| Create inspection with Passed | Success |
| Create inspection with Failed | Success |
| Create inspection with invalid result | Bad Request |
| Inspect a Rented unit | Bad Request |
| Inspect a Reserved unit | Bad Request |
| Inspect a Retired unit | Bad Request |
| Get nonexistent inspection ID | Not Found |

**Important:** Maintenance records cannot be transferred to another equipment unit. Inspection records are also read-only after creation to preserve inspection history.

---

### 9. Final Verification Checklist

- [ ] Maintenance CRUD endpoints tested.
- [ ] Maintenance history endpoint tested.
- [ ] Equipment status changes to Maintenance when maintenance starts.
- [ ] Equipment status changes to UnderInspection when maintenance completes.
- [ ] Passed inspection changes equipment status to Available.
- [ ] Failed inspection changes equipment status to Maintenance.
- [ ] Inspection history endpoint tested.
- [ ] Invalid inspection results rejected.
- [ ] Inspection records retained for audit history.
