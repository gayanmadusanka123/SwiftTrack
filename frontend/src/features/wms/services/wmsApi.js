import axios from 'axios'

const wmsApi = axios.create({
  baseURL: 'https://localhost:7242/api/wms',
  headers: {
    'Content-Type': 'application/json',
  },
})

wmsApi.interceptors.request.use((config) => {
  const token = sessionStorage.getItem('accessToken')

  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }

  return config
})

wmsApi.interceptors.response.use(
  (response) => response,
  (error) => {
    const message =
      error.response?.data?.message ||
      error.response?.data?.title ||
      error.message ||
      'The WMS request failed. Please try again.'

    return Promise.reject(new Error(message))
  },
)

export default wmsApi
