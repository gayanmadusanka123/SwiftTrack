import wmsApi from './wmsApi'

function assertSpecifications(data) {
  if (!Array.isArray(data)) {
    throw new Error('The camera specifications endpoint returned an unexpected response.')
  }

  return data
}

export async function listCameraSpecifications() {
  const { data } = await wmsApi.get('/camera-specifications')
  return assertSpecifications(data)
}

export async function createCameraSpecifications(modelId, specifications) {
  const { data } = await wmsApi.post(
    `/camera-specifications/${modelId}`,
    specifications,
  )
  return data
}

export async function updateCameraSpecifications(modelId, specifications) {
  const { data } = await wmsApi.put(
    `/camera-specifications/${modelId}`,
    specifications,
  )
  return data
}

export async function deleteCameraSpecifications(modelId) {
  await wmsApi.delete(`/camera-specifications/${modelId}`)
}
