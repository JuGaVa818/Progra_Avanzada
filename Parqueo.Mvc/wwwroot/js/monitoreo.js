(() => {
    const provinceSelect = document.getElementById("provincia");
    const parkingSelect = document.getElementById("parqueo");
    const dateInput = document.getElementById("fecha");
    const applyButton = document.getElementById("consultar");
    const feedback = document.getElementById("feedback");
    const connectionStatus = document.getElementById("connection-status");
    function currentLocalDate() {
        const now = new Date();
        return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, "0")}-${String(now.getDate()).padStart(2, "0")}`;
    }

    const charts = [];
    const chartDefinitions = [
        {
            id: "chart-total",
            datasets: [
                { key: "total", label: "Total", color: "#e34747" },
                { key: "sedan", label: "Sedán", color: "#23a965" },
                { key: "cuatroPorCuatro", label: "4x4", color: "#5985dc" },
                { key: "otros", label: "Otros", color: "#e5a528" }
            ]
        },
        { id: "chart-sedan", datasets: [{ key: "total", label: "Total", color: "#e34747" }, { key: "sedan", label: "Sedán", color: "#23a965" }] },
        { id: "chart-4x4", datasets: [{ key: "total", label: "Total", color: "#e34747" }, { key: "cuatroPorCuatro", label: "4x4", color: "#5985dc" }] },
        { id: "chart-otros", datasets: [{ key: "total", label: "Total", color: "#e34747" }, { key: "otros", label: "Otros", color: "#e5a528" }] }
    ];

    const connection = new signalR.HubConnectionBuilder()
        .withUrl(window.parqueoMonitoreo.hubUrl)
        .withAutomaticReconnect()
        .build();

    function showFeedback(message, isError = false) {
        feedback.textContent = message;
        feedback.classList.toggle("error", isError);
        feedback.hidden = !message;
    }

    function setConnectionState(state, label) {
        connectionStatus.className = `connection-status ${state}`;
        connectionStatus.lastElementChild.textContent = label;
    }

    async function getJson(url) {
        const response = await fetch(url, { headers: { Accept: "application/json" } });
        if (!response.ok) {
            const body = await response.json().catch(() => null);
            throw new Error(body?.detail ?? `La consulta falló (HTTP ${response.status}).`);
        }
        return response.json();
    }

    async function loadProvinces() {
        try {
            const provinces = await getJson("/monitoreo/provincias");
            provinceSelect.replaceChildren(new Option("Seleccione una provincia", ""));
            provinces.forEach(province => provinceSelect.add(new Option(province, province)));
            if (provinces.length === 0) {
                showFeedback("No hay provincias registradas en la base de datos.");
            } else {
                showFeedback("");
            }
            if (provinces.length === 1) {
                provinceSelect.value = provinces[0];
                await loadParkings();
            }
            updateApplyState();
        } catch (error) {
            provinceSelect.replaceChildren(new Option("No se pudieron cargar provincias", ""));
            showFeedback(error.message, true);
        }
    }

    async function loadParkings() {
        const province = provinceSelect.value;
        parkingSelect.disabled = true;
        parkingSelect.replaceChildren(new Option(
            province ? "Cargando parqueos…" : "Seleccione una provincia", ""));
        if (!province) {
            updateApplyState();
            return;
        }

        try {
            const parkings = await getJson(
                `/monitoreo/parqueos?provincia=${encodeURIComponent(province)}`);
            parkingSelect.replaceChildren(new Option("Seleccione un parqueo", ""));
            parkings.forEach(parking =>
                parkingSelect.add(new Option(parking.nombre, parking.id)));
            parkingSelect.disabled = parkings.length === 0;
            if (parkings.length === 0) {
                showFeedback("No hay parqueos registrados en esta provincia.");
            } else {
                showFeedback("");
            }
        } catch (error) {
            parkingSelect.replaceChildren(new Option("No se pudieron cargar parqueos", ""));
            showFeedback(error.message, true);
        }
        updateApplyState();
        await updateGroup();
    }

    function updateApplyState() {
        applyButton.disabled = !provinceSelect.value || !parkingSelect.value || !dateInput.value;
    }

    function selectedMovement() {
        return document.querySelector('input[name="movimiento"]:checked').value;
    }

    function selectedDateIsToday() {
        return dateInput.value === currentLocalDate();
    }

    function chartDataFor(definition, rows, labels) {
        return {
            labels,
            datasets: definition.datasets.map(series => ({
                label: series.label,
                data: rows.map(row => row[series.key]),
                borderColor: series.color,
                backgroundColor: series.color,
                borderWidth: series.key === "total" ? 3 : 2,
                pointRadius: 2,
                pointHoverRadius: 5,
                tension: 0.25,
                fill: false
            }))
        };
    }

    function renderCharts(rows) {
        const labels = rows.map(row => `${String(row.hora).padStart(2, "0")}:00`);
        chartDefinitions.forEach((definition, index) => {
            const canvas = document.getElementById(definition.id);
            const data = chartDataFor(definition, rows, labels);
            if (charts[index]) {
                charts[index].data = data;
                charts[index].update();
                return;
            }

            charts[index] = new Chart(canvas, {
                type: "line",
                data,
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    interaction: { intersect: false, mode: "index" },
                    plugins: {
                        legend: { position: "bottom", labels: { usePointStyle: true, boxWidth: 8 } },
                        tooltip: { callbacks: { title: items => `Hora ${items[0].label}` } }
                    },
                    scales: {
                        x: { grid: { display: false }, title: { display: true, text: "Hora del día" } },
                        y: { beginAtZero: true, ticks: { precision: 0 }, title: { display: true, text: "Vehículos" } }
                    }
                }
            });
        });
    }

    async function consult() {
        if (applyButton.disabled) return;
        updateApplyState();
        showFeedback("Consultando estadísticas…");
        try {
            const query = new URLSearchParams({
                idParqueo: parkingSelect.value,
                fecha: dateInput.value,
                movimiento: selectedMovement()
            });
            const result = await getJson(`/monitoreo/datos?${query}`);
            renderCharts(result.horas);
            const movement = selectedMovement() === "ingresos" ? "entradas" : "salidas";
            showFeedback(
                `Mostrando ${movement} de ${parkingSelect.selectedOptions[0].text} ` +
                `el ${dateInput.value}${selectedDateIsToday() ? " · actualización en tiempo real activa" : ""}.`);
        } catch (error) {
            showFeedback(error.message, true);
        }
    }

    async function updateGroup() {
        if (connection.state !== signalR.HubConnectionState.Connected) return;
        const joinedParking = Number(parkingSelect.dataset.joined || 0);
        if (joinedParking > 0) {
            await connection.invoke("SalirDelParqueo", joinedParking);
        }
        delete parkingSelect.dataset.joined;
        if (parkingSelect.value) {
            await connection.invoke("UnirseAlParqueo", Number(parkingSelect.value));
            parkingSelect.dataset.joined = parkingSelect.value;
        }
    }

    connection.on("MovimientoActualizado", async event => {
        if (String(event.idParqueo) !== parkingSelect.value ||
            event.movimiento !== selectedMovement() ||
            event.fecha !== dateInput.value ||
            !selectedDateIsToday()) {
            return;
        }
        await consult();
    });

    connection.onreconnecting(() => setConnectionState("", "Reconectando SignalR…"));
    connection.onreconnected(async () => {
        setConnectionState("connected", "Tiempo real conectado");
        await updateGroup();
        if (selectedDateIsToday() && parkingSelect.value) await consult();
    });
    connection.onclose(() => {
        setConnectionState("disconnected", "SignalR desconectado; reintentando…");
        window.setTimeout(startConnection, 5000);
    });

    async function startConnection() {
        try {
            await connection.start();
            setConnectionState("connected", "Tiempo real conectado");
            await updateGroup();
        } catch {
            setConnectionState("disconnected", "No se pudo conectar; reintentando…");
            window.setTimeout(startConnection, 5000);
        }
    }

    provinceSelect.addEventListener("change", loadParkings);
    parkingSelect.addEventListener("change", async () => {
        updateApplyState();
        await updateGroup();
    });
    dateInput.addEventListener("change", updateApplyState);
    document.querySelectorAll('input[name="movimiento"]').forEach(radio =>
        radio.addEventListener("change", () => {
            if (selectedDateIsToday() && parkingSelect.value && charts.length) consult();
        }));
    applyButton.addEventListener("click", consult);

    loadProvinces();
    startConnection();
})();
