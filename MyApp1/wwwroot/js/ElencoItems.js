var currentId
var currentRow
const tbody = document.querySelector(".tbody")
const noItems = document.querySelector(".noItems")
var html = ""
var inp = document.querySelector(".inp")
const btDel = document.querySelector("#buttonDelete")
const btCre = document.querySelector("#buttonCreate")
const btEd = document.querySelector("#buttonEdit")
var bt = null
const inpId = document.querySelector(".inp-id")
const inpName = document.querySelector(".inp-name")
const inpPrice = document.querySelector(".inp-price")
const inpCat = document.querySelector(".op-cat")
const inpImg = document.querySelector(".inp-img")
const htmlContent = document.querySelector("html")
var resultForm;

getItems("")

var deleteModal = new bootstrap.Modal(
    document.querySelector("#delete-modal")
)

var createModal = bootstrap.Modal.getOrCreateInstance(
    document.querySelector("#create-modal")
)

var editModal = bootstrap.Modal.getOrCreateInstance(
    document.querySelector("#edit-modal")
)

if(tbody.children.length === 0){
    noItems.style.display = "block";
}else{
    noItems.style.display = "none";
}

async function getItems(input) {
    var response = await fetch(`/Items/GetItems?input=${encodeURIComponent(input)}`)

    console.log(response)

    if (!response.ok) {
        throw new Error("Impossibile prelevare gli items")
    }

    var result = await response.json()

    console.log(result.length)

    if (result.length !== 0) {
        noItems.style.display = "none"
        
        console.log(result)
        itemsInterface(result)
    } else {
        tbody.innerHTML = ""
        noItems.textContent = "No items found!"
        noItems.style.display = "flex"
    }
}
function itemsInterface(res) {
    html = ""
    console.log(res)
    
    try {
        res.forEach(item => {
            console.log(item.name)
            html +=
                `
                <tr class="align-middle">
                    <td><img src="${item.image}?v=${item.imageVers}" width="100" height="100"></td>
                    <td>${item.name}</td>
                    <td>${item.price}$</td>
                    <td>${item.serNum}</td>
                    <th>${item.categ}</th>
                    <td>
                        <button class="btn btn-secondary bt-ed" id-item="${item.id}">Edit</button>
                        <button class="btn btn-secondary bt-del" id-item="${item.id}">Delete</button>
                    </td>
                </tr>
                `
        })
    } catch (e) {
        console.log(e)
    }

    tbody.innerHTML = html
}

function delItem(id, button){
    currentId = id
    currentRow = button.closest("tr")

    deleteModal.show()
}

tbody.addEventListener("click", async event => {
    bt = event.target.closest(".bt-del")
    
    if(!bt){
        return
    }

    delItem(bt.getAttribute("id-item"), bt)
})
async function edItem(id){
    currentId = id;
    const response = await fetch(`/Items/Edit?id=${encodeURIComponent(currentId)}`)

    if (!response.ok) {
        throw new Error(`Error status: ${response.status}`);
    }

    const result = await response.json()

    console.log(result)

    inpId.value = result.id
    inpName.value = result.name
    inpPrice.value = result.price
    inpCat.value = result.categoryId

    editModal.show();
}

tbody.addEventListener("click", async event => {
    bt = event.target.closest(".bt-ed")
    
    if (!bt) {
        return
    }

    console.log(bt.getAttribute("id-item"))
    edItem(bt.getAttribute("id-item"))
})

btDel.addEventListener("click", async () =>{
    const response = await fetch(`/Items/DeleteItem?id=${encodeURIComponent(currentId)}`,
        {
            method: "POST",
            headers:
            {
                "RequestVerificationToken": document.querySelector('input[name="__RequestVerificationToken"]').value
            }
        }
    )

    if(response.ok){
        currentRow.remove()
        deleteModal.hide()

        if (tbody.children.length === 0) {
            noItems.textContent = "No items found!"
            noItems.style.display = "flex";
        }
    }else{
        alert("unable to delete the item!")
    }
})

/*
btEd.addEventListener("click", async () => {
    const form = document.querySelector("#edit-modal .editForm")
    const data = new FormData(form)

    for (const value of data.entries()) {
    console.log(value);
}

    const response = await fetch(`/Items/Edit?id=${encodeURIComponent(currentId)}`,
        {
            method: "POST",
            headers:
            {
                "RequestVerificationToken": document.querySelector('input[name="__RequestVerificationToken"]').value
            },
            body: data
        }
    )

    

    const type = response.headers.get("content-type")

    if(type && type === "application/json"){
        const result = await response.json()

        if (!result.ok) {
            if(result.message === "Dati non validi."){
                alert("No item values were modified!")
            }else{
                throw new Error(`Error status: ${response.status}`)
            }
        
        }
    }else{
        
    }

    
})
*/

btCre.addEventListener("click", () =>{
    createModal.show()
})

function resetForm(type) {

    var form

    if (type === "create") {
        form = document.querySelector("#create-modal .createForm")
    } else if (type === "edit"){
        form = document.querySelector("#edit-modal .editForm")
    }

    console.log(form.getAttribute("id"))

    form.reset()

    form.querySelectorAll("input[type='file'], input:not([type='file']), select, textarea").forEach(field => {
        field.value = ""
    })

    form.querySelectorAll(".field-validation-error, .validation-summary-errors").forEach(element => {
        element.textContent = ""
        element.classList.remove("field-validation-error", "validation-summary-errors")
    })

    form.querySelectorAll(".input-validation-error, .is-invalid, .was-validated").forEach(element => {
        element.classList.remove("input-validation-error", "is-invalid", "was-validated")
    })
}

document.querySelector("#create-modal").addEventListener("hidden.bs.modal", () => resetForm("create"))

document.querySelector("#edit-modal").addEventListener("hidden.bs.modal", () => resetForm("edit"))

document.addEventListener("DOMContentLoaded", () => {

    inp.addEventListener("keyup", () => {
        getItems(inp.value)
    })
})
