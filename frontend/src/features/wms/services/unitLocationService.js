import wmsApi from './wmsApi'

function assertHistory(data) {
  if (!Array.isArray(data)) {
    throw new Error('The equipment location history endpoint returned an unexpected response.')
  }

  return data
}

export async function moveEquipmentUnit(equipmentUnitId, assignment) {
  const { data } = await wmsApi.put(
    `/equipment-units/${equipmentUnitId}/location`,
    assignment,
  )
  return data
}

export async function getEquipmentLocationHistory(equipmentUnitId) {
  const { data } = await wmsApi.get(
    `/equipment-units/${equipmentUnitId}/location-history`,
  )
  return assertHistory(data)
}
