import wmsApi from './wmsApi'

function assertCollection(data) {
  if (!Array.isArray(data)) {
    throw new Error('The storage locations endpoint returned an unexpected response.')
  }

  return data
}

export async function listStorageLocations() {
  const { data } = await wmsApi.get('/storage-locations')
  return assertCollection(data)
}

export async function createStorageLocation(location) {
  const { data } = await wmsApi.post('/storage-locations', location)
  return data
}

export async function updateStorageLocation(id, location) {
  const { data } = await wmsApi.put(`/storage-locations/${id}`, location)
  return data
}

export async function deactivateStorageLocation(id) {
  await wmsApi.delete(`/storage-locations/${id}`)
}

export async function listLocationEquipment(locationId) {
  const { data } = await wmsApi.get(
    `/storage-locations/${locationId}/equipment-units`,
  )
  return assertCollection(data)
}
