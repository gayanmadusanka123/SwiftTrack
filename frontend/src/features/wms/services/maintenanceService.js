import wmsApi from './wmsApi'

function assertRecords(data) {
  if (!Array.isArray(data)) {
    throw new Error('The maintenance records endpoint returned an unexpected response.')
  }

  return data
}

export async function listMaintenanceRecords() {
  const { data } = await wmsApi.get('/maintenance-records')
  return assertRecords(data)
}

export async function getMaintenanceHistory(equipmentUnitId) {
  const { data } = await wmsApi.get(
    `/maintenance-records/equipment-unit/${equipmentUnitId}`,
  )
  return assertRecords(data)
}

export async function createMaintenanceRecord(record) {
  const { data } = await wmsApi.post('/maintenance-records', record)
  return data
}

export async function updateMaintenanceRecord(id, record) {
  const { data } = await wmsApi.put(`/maintenance-records/${id}`, record)
  return data
}

export async function cancelMaintenanceRecord(id) {
  const { data } = await wmsApi.delete(`/maintenance-records/${id}`)
  return data
}
