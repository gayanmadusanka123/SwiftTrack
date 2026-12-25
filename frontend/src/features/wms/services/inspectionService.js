import wmsApi from './wmsApi'

function assertRecords(data) {
  if (!Array.isArray(data)) {
    throw new Error('The inspection records endpoint returned an unexpected response.')
  }

  return data
}

export async function listInspectionRecords() {
  const { data } = await wmsApi.get('/inspection-records')
  return assertRecords(data)
}

export async function getInspectionHistory(equipmentUnitId) {
  const { data } = await wmsApi.get(
    `/inspection-records/equipment-unit/${equipmentUnitId}`,
  )
  return assertRecords(data)
}

export async function createInspectionRecord(record) {
  const { data } = await wmsApi.post('/inspection-records', record)
  return data
}
